using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Application;

/// <summary>
/// The password, the authorization code and the personal data of a contact never reach an address, a log line, an
/// exception message or a printed result.
/// </summary>
public sealed class CentralNicSecretHandlingTests
{
    /// <summary>The authorization code of a transfer. Made up.</summary>
    private const string TransferCode = "Transfer-Code-0001";

    /// <summary>
    /// Across a registration, a refused registration, a transfer and a read of the code, no request address carries the
    /// password or the code, and no log line carries the password, the code or the contact.
    /// </summary>
    [Fact]
    public async Task Operations_NeverPutASecretInAnAddressOrALogLine()
    {
        var harness = new CentralNicHarness();
        await harness.Plugin.RegisterAsync(CentralNicHarness.Registration("example.com"), default);
        harness.Server.Answer(CentralNicCommands.AddDomain, 549);
        await harness.Plugin.RegisterAsync(CentralNicHarness.Registration("example.net"), default);
        await harness.Plugin.TransferAsync(
            new RegistrarTransferContext(
                CentralNicHarness.Connection(),
                "example.org",
                TransferCode,
                false,
                CentralNicHarness.Contact()),
            default);
        await harness.Plugin.GetEppCodeAsync(CentralNicHarness.ContextOf("example.com"), default);

        var secrets = new[] { CentralNicHarness.Password, TransferCode, "Auth-Code-0001", "ada@example.org" };
        foreach (var request in harness.Server.Requests)
        {
            var address = request.Uri.ToString();
            Assert.All(secrets, secret => Assert.DoesNotContain(secret, address, StringComparison.Ordinal));
        }

        foreach (var (_, message) in harness.Logger.Entries)
        {
            Assert.All(secrets, secret => Assert.DoesNotContain(secret, message, StringComparison.Ordinal));
        }

        Assert.NotEmpty(harness.Logger.Entries);
    }

    /// <summary>The exception of an unreachable API names the command and nothing that was sent.</summary>
    [Fact]
    public async Task Unavailable_MessageCarriesNoSecret()
    {
        var harness = new CentralNicHarness();
        harness.Server.Answer(CentralNicCommands.AddContact, 421);

        var error = await Assert.ThrowsAsync<CentralNicUnavailableException>(
            () => harness.Plugin.RegisterAsync(CentralNicHarness.Registration("example.com"), default));

        Assert.Contains("AddContact", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(CentralNicHarness.Password, error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("ada@example.org", error.Message, StringComparison.Ordinal);
    }

    /// <summary>A printed authorization code, transfer order and domain read hide the code.</summary>
    [Fact]
    public async Task PrintedValues_HideTheCode()
    {
        var harness = new CentralNicHarness();
        harness.Hold("example.com");

        var code = await harness.Plugin.GetEppCodeAsync(CentralNicHarness.ContextOf("example.com"), default);
        var order = new CentralNicTransferOrder("example.com", TransferCode, 1, new("P-1", "P-1", "P-1", "P-1"));
        var info = new CentralNicDomainInfo("example.com", [], null, null, null, null, "Auth-Code-0001", [], null);

        RegistrarContract.AssertHidesSecrets(code, "Auth-Code-0001");
        Assert.DoesNotContain(TransferCode, order.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("Auth-Code-0001", info.ToString(), StringComparison.Ordinal);
    }
}
