using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Application;

/// <summary>
/// Registration, availability and prices: success, a vendor error code, a timeout that leaves the order pending, and
/// the
/// retry after a lost answer that must not register twice.
/// </summary>
public sealed class CentralNicRegistrationTests
{
    /// <summary>
    /// A free name is registered with new contact handles and the nameservers, and the order is active.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_FreeName_RegistersOnce()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.RegisterAsync(CentralNicHarness.Registration("example.com"), default);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal("example.com", result.Value?.RegistrarRef);
        Assert.Equal(new DateTimeOffset(2027, 11, 12, 10, 0, 0, TimeSpan.Zero), result.Value?.ExpiresAt);
        Assert.False(result.Value?.RequiresPolling);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.AddDomain));
        var add = harness.Server.Requests.Single(call => call.Command == CentralNicCommands.AddDomain);
        Assert.Equal("1", add.Field("period"));
        Assert.Equal("ns1.example.net", add.Field("nameserver0"));
        Assert.Equal("ns2.example.net", add.Field("nameserver1"));
        Assert.Equal(add.Field("ownercontact0"), add.Field("billingcontact0"));
    }

    /// <summary>
    /// A credit limit refusal (546) is answered as insufficient funds, and the code is logged, not the text.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_CreditLimitExceeded_IsRefusedForFunds()
    {
        var harness = new CentralNicHarness();
        harness.Server.Answer(CentralNicCommands.AddDomain, 546);

        var result = await harness.Plugin.RegisterAsync(CentralNicHarness.Registration("example.com"), default);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.InsufficientFunds, result.Reason);
        var warning = Assert.Single(harness.Logger.MessagesAt(Microsoft.Extensions.Logging.LogLevel.Warning));
        Assert.Contains("AddDomain", warning, StringComparison.Ordinal);
        Assert.Contains("546", warning, StringComparison.Ordinal);
        Assert.DoesNotContain("Credit limit", warning, StringComparison.Ordinal);
    }

    /// <summary>A name the registry already holds for someone else is refused as unavailable.</summary>
    [Fact]
    public async Task RegisterAsync_NameTakenElsewhere_IsRefusedAsUnavailable()
    {
        var harness = new CentralNicHarness();
        harness.Server.TakenNames.Add("example.com");

        var result = await harness.Plugin.RegisterAsync(CentralNicHarness.Registration("example.com"), default);

        Assert.Equal(RegistrarRefusalReason.DomainUnavailable, result.Reason);
    }

    /// <summary>
    /// When the registration gets no answer before the deadline the call throws, so the host keeps the order pending,
    /// and nothing reports it as registered.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_Timeout_ThrowsAndReportsNothing()
    {
        var harness = new CentralNicHarness();
        harness.Server.Stall(CentralNicCommands.AddDomain);

        var pending = harness.Plugin.RegisterAsync(CentralNicHarness.Registration("example.com"), default);
        while (harness.Server.Count(CentralNicCommands.AddDomain) == 0)
        {
            await Task.Yield();
        }

        harness.Time.Advance(CentralNicHarness.Deadline + TimeSpan.FromSeconds(1));

        await Assert.ThrowsAsync<CentralNicUnavailableException>(() => pending);
        Assert.Empty(harness.Server.Domains);
    }

    /// <summary>A temporary failure code (421) throws, so the order stays pending.</summary>
    [Fact]
    public async Task RegisterAsync_TemporaryFailure_Throws()
    {
        var harness = new CentralNicHarness();
        harness.Server.Answer(CentralNicCommands.AddDomain, 421);

        await Assert.ThrowsAsync<CentralNicUnavailableException>(
            () => harness.Plugin.RegisterAsync(CentralNicHarness.Registration("example.com"), default));
    }

    /// <summary>
    /// The registration takes effect but its answer is lost; the host's retry reads the account first, finds the domain
    /// and answers it as applied, and AddDomain is sent once only.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_RetryAfterLostAnswer_DoesNotRegisterTwice()
    {
        var harness = new CentralNicHarness();
        harness.Server.DropAnswerOf(CentralNicCommands.AddDomain);
        var context = CentralNicHarness.Registration("example.com");

        await Assert.ThrowsAsync<CentralNicUnavailableException>(() => harness.Plugin.RegisterAsync(context, default));
        var retry = await harness.Plugin.RegisterAsync(context, default);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Equal("example.com", retry.Value?.RegistrarRef);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.AddDomain));
    }

    /// <summary>Repeated registrations satisfy the SDK contract: one registration, then the same reference.</summary>
    [Fact]
    public async Task RegisterAsync_Repeated_MeetsTheContract()
    {
        var harness = new CentralNicHarness();

        await RegistrarContract.AssertRegisterIsIdempotentAsync(
            harness.Plugin,
            CentralNicHarness.Registration("example.com"));

        Assert.Equal(1, harness.Server.Count(CentralNicCommands.AddDomain));
    }

    /// <summary>
    /// A registration with one nameserver is refused before anything is sent, as AddDomain needs two.
    /// </summary>
    [Fact]
    public async Task RegisterAsync_OneNameserver_IsRefusedWithoutACall()
    {
        var harness = new CentralNicHarness();
        var context = CentralNicHarness.Registration("example.com") with { Nameservers = ["ns1.example.net"] };

        var result = await harness.Plugin.RegisterAsync(context, default);

        Assert.Equal(RegistrarRefusalReason.NameserverInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A connection without a password is refused for access, and nothing is sent.</summary>
    [Fact]
    public async Task RegisterAsync_NotConfigured_IsDenied()
    {
        var harness = new CentralNicHarness();
        var context = CentralNicHarness.Registration("example.com") with
        {
            Connection = new RegistrarConnection(CentralNicHarness.Login, null, null, null, false),
        };

        var result = await harness.Plugin.RegisterAsync(context, default);

        Assert.Equal(RegistrarRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>CheckDomain code 210 is available and 211 is registered.</summary>
    [Fact]
    public async Task CheckAvailabilityAsync_ReadsTheDocumentedCodes()
    {
        var harness = new CentralNicHarness();
        harness.Server.TakenNames.Add("taken.com");

        var free = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(CentralNicHarness.Connection(), "free.com"),
            default);
        var taken = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(CentralNicHarness.Connection(), "taken.com"),
            default);

        Assert.True(free.Value?.IsAvailable);
        Assert.False(taken.Value?.IsAvailable);
        Assert.Equal(RegistrarAvailabilityReason.Registered, taken.Value?.Reason);
    }

    /// <summary>The price list holds the active zones with their one-year fees; an inactive zone is left out.</summary>
    [Fact]
    public async Task GetTldPricingAsync_ReadsTheActiveZones()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.GetTldPricingAsync(
            new RegistrarPricingContext(CentralNicHarness.Connection()),
            default);

        var prices = result.Value ?? [];
        Assert.Equal(new[] { "com", "net" }, prices.Select(price => price.Tld));
        var net = prices[1];
        Assert.Equal("USD", net.Currency);
        Assert.Equal(12.75m, net.Register[1]);
        Assert.Equal(11.25m, net.Renew[1]);
        Assert.Equal(10.00m, net.Transfer[1]);
        Assert.False(net.Register.ContainsKey(2));
    }
}
