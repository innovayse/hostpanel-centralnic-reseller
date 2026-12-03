using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Application;

/// <summary>Nameservers, transfer lock, renewal mode, authorization code, outgoing transfer and contacts.</summary>
public sealed class CentralNicSettingsTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>New nameservers are set once; the same set in another order is applied already.</summary>
    [Fact]
    public async Task SetNameserversAsync_SetsOnceAndRepeatsAsApplied()
    {
        var harness = new CentralNicHarness();
        var held = harness.Hold(Name);
        var context = new RegistrarNameserversContext(
            CentralNicHarness.Connection(),
            new RegistrarDomain(Name, Name),
            ["NS2.example.org", "ns1.example.org"]);

        await RegistrarContract.AssertSetNameserversIsIdempotentAsync(harness.Plugin, context);

        Assert.Equal(new[] { "ns2.example.org", "ns1.example.org" }, held.Nameservers);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.ModifyDomain));
    }

    /// <summary>A nameserver that is not a host name is refused before anything is changed.</summary>
    [Fact]
    public async Task SetNameserversAsync_InvalidHost_IsRefused()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(
                CentralNicHarness.Connection(),
                new RegistrarDomain(Name, Name),
                ["bad host", "ns2.example.org"]),
            default);

        Assert.Equal(RegistrarRefusalReason.NameserverInvalid, result.Reason);
        Assert.Equal(0, harness.Server.Count(CentralNicCommands.ModifyDomain));
    }

    /// <summary>The lock is switched with <c>transferlock</c>, once; a repeat is applied.</summary>
    [Fact]
    public async Task SetRegistrarLockAsync_SwitchesOnce()
    {
        var harness = new CentralNicHarness();
        var held = harness.Hold(Name);
        var context = new RegistrarFlagContext(CentralNicHarness.Connection(), new RegistrarDomain(Name, Name), false);

        await RegistrarContract.AssertSetRegistrarLockIsIdempotentAsync(harness.Plugin, context);

        Assert.Equal("0", held.TransferLock);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.ModifyDomain));
    }

    /// <summary>Auto-renew sets the AUTORENEW mode, and off sets AUTOEXPIRE.</summary>
    [Fact]
    public async Task SetAutoRenewAsync_SetsTheRenewalMode()
    {
        var harness = new CentralNicHarness();
        var held = harness.Hold(Name);
        var on = new RegistrarFlagContext(CentralNicHarness.Connection(), new RegistrarDomain(Name, Name), true);

        await RegistrarContract.AssertSetAutoRenewIsIdempotentAsync(harness.Plugin, on);
        Assert.Equal("AUTORENEW", held.RenewalMode);

        await harness.Plugin.SetAutoRenewAsync(on with { Enabled = false }, default);
        Assert.Equal("AUTOEXPIRE", held.RenewalMode);
    }

    /// <summary>WHOIS privacy has no documented parameter, so it is not supported and nothing is sent.</summary>
    [Fact]
    public async Task SetWhoisPrivacyAsync_IsNotSupported()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.SetWhoisPrivacyAsync(
            new RegistrarFlagContext(CentralNicHarness.Connection(), new RegistrarDomain(Name, Name), true),
            default);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// The code StatusDomain answers is returned; with none, SetAuthCode sets one and it is returned.
    /// </summary>
    [Fact]
    public async Task GetEppCodeAsync_ReadsOrSetsTheCode()
    {
        var harness = new CentralNicHarness();
        var held = harness.Hold(Name);

        var existing = await harness.Plugin.GetEppCodeAsync(CentralNicHarness.ContextOf(Name), default);
        held.AuthCode = string.Empty;
        var created = await harness.Plugin.GetEppCodeAsync(CentralNicHarness.ContextOf(Name), default);

        Assert.Equal("Auth-Code-0001", existing.Value?.Code);
        Assert.Equal("Auth-Code-New1", created.Value?.Code);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.SetAuthCode));
    }

    /// <summary>An outgoing transfer unlocks the domain once; a repeat is applied.</summary>
    [Fact]
    public async Task InitiateOutgoingTransferAsync_UnlocksOnce()
    {
        var harness = new CentralNicHarness();
        var held = harness.Hold(Name);

        await RegistrarContract.AssertInitiateOutgoingTransferIsIdempotentAsync(
            harness.Plugin,
            CentralNicHarness.ContextOf(Name));

        Assert.Equal("0", held.TransferLock);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.ModifyDomain));
    }

    /// <summary>The registrant is read through its handle.</summary>
    [Fact]
    public async Task GetContactAsync_ReadsTheRegistrant()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.GetContactAsync(CentralNicHarness.ContextOf(Name), default);

        Assert.Equal("ada@example.org", result.Value?.Email);
        Assert.Equal("US", result.Value?.Country);
    }

    /// <summary>
    /// New contact details create a handle and set it on the domain; the same details again are applied.
    /// </summary>
    [Fact]
    public async Task SetContactAsync_ChangesOnce()
    {
        var harness = new CentralNicHarness();
        var held = harness.Hold(Name);
        var context = new RegistrarContactContext(
            CentralNicHarness.Connection(),
            new RegistrarDomain(Name, Name),
            CentralNicHarness.Contact("new@example.org"));

        await RegistrarContract.AssertSetContactIsIdempotentAsync(harness.Plugin, context);

        Assert.StartsWith("P-NEW", held.OwnerContact, StringComparison.Ordinal);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.ModifyDomain));
    }

    /// <summary>A change on a domain the account does not hold is not found.</summary>
    [Fact]
    public async Task SetRegistrarLockAsync_UnknownDomain_IsNotFound()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.SetRegistrarLockAsync(
            new RegistrarFlagContext(CentralNicHarness.Connection(), new RegistrarDomain(Name, Name), true),
            default);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
    }
}
