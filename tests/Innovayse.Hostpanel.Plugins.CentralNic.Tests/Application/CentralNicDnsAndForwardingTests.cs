using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Application;

/// <summary>The DNS records, the DNS zone switch and the e-mail forwarding rules.</summary>
public sealed class CentralNicDnsAndForwardingTests
{
    /// <summary>The domain the tests work on.</summary>
    private const string Name = "example.com";

    /// <summary>An A record of the zone apex.</summary>
    private static readonly RegistrarDnsRecord Apex =
        new(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", 3600, null);

    /// <summary>Gets the domain the tests work on.</summary>
    private static RegistrarDomain Domain => new(Name, Name);

    /// <summary>The records of the zone are read from the documented lines.</summary>
    [Fact]
    public async Task GetDnsRecordsAsync_ReadsTheZone()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);
        harness.Server.Zones[Name] = ["@ 3600 IN A 192.0.2.1", "example.com. 28800 IN MX 10 mail.example.com."];

        var result = await harness.Plugin.GetDnsRecordsAsync(CentralNicHarness.ContextOf(Name), default);

        Assert.Equal(2, result.Value?.Count);
        Assert.Equal(10, result.Value?[1].Priority);
    }

    /// <summary>A domain without a zone has no records.</summary>
    [Fact]
    public async Task GetDnsRecordsAsync_NoZone_IsEmpty()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.GetDnsRecordsAsync(CentralNicHarness.ContextOf(Name), default);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value);
    }

    /// <summary>A record added to a domain without a zone creates the zone with it; a repeat is applied.</summary>
    [Fact]
    public async Task AddDnsRecordAsync_CreatesTheZoneOnce()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);

        await RegistrarContract.AssertAddDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordContext(CentralNicHarness.Connection(), Domain, Apex));

        Assert.Equal(new[] { "@ 3600 IN A 192.0.2.1" }, harness.Server.Zones[Name]);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.AddDnsZone));
        Assert.Equal(0, harness.Server.Count(CentralNicCommands.ModifyDnsZone));
    }

    /// <summary>An update removes the line the API wrote and adds the new one in one command.</summary>
    [Fact]
    public async Task UpdateDnsRecordAsync_ReplacesTheLine()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);
        harness.Server.Zones[Name] = ["example.com. 3600 IN A 192.0.2.1"];

        var result = await harness.Plugin.UpdateDnsRecordAsync(
            new RegistrarDnsRecordUpdateContext(
                CentralNicHarness.Connection(),
                Domain,
                Apex,
                Apex with { Value = "192.0.2.2" }),
            default);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(new[] { "@ 3600 IN A 192.0.2.2" }, harness.Server.Zones[Name]);
        var modify = harness.Server.Requests.Single(call => call.Command == CentralNicCommands.ModifyDnsZone);
        Assert.Equal("example.com. 3600 IN A 192.0.2.1", modify.Field("delrr0"));
    }

    /// <summary>A record is deleted once; deleting it again is applied.</summary>
    [Fact]
    public async Task DeleteDnsRecordAsync_DeletesOnce()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);
        harness.Server.Zones[Name] = ["@ 3600 IN A 192.0.2.1"];

        await RegistrarContract.AssertDeleteDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordRemovalContext(CentralNicHarness.Connection(), Domain, Apex));

        Assert.Empty(harness.Server.Zones[Name]);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.ModifyDnsZone));
    }

    /// <summary>A record that does not fit its type is refused without a call that changes anything.</summary>
    [Fact]
    public async Task AddDnsRecordAsync_InvalidRecord_IsRefused()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);

        var result = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(CentralNicHarness.Connection(), Domain, Apex with { Priority = 10 }),
            default);

        Assert.Equal(RegistrarRefusalReason.DnsRecordInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The DNS switch creates the zone once when on, and deletes it once when off.</summary>
    [Fact]
    public async Task SetDnsManagementAsync_CreatesAndDeletesTheZoneOnce()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);
        var on = new RegistrarFlagContext(CentralNicHarness.Connection(), Domain, true);

        await RegistrarContract.AssertSetDnsManagementIsIdempotentAsync(harness.Plugin, on);
        Assert.True(harness.Server.Zones.ContainsKey(Name));

        await RegistrarContract.AssertSetDnsManagementIsIdempotentAsync(harness.Plugin, on with { Enabled = false });
        Assert.False(harness.Server.Zones.ContainsKey(Name));
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.AddDnsZone));
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.DeleteDnsZone));
    }

    /// <summary>A forwarding rule is added with the full source address, once.</summary>
    [Fact]
    public async Task AddEmailForwardingRuleAsync_AddsOnce()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);

        await RegistrarContract.AssertAddEmailForwardingRuleIsIdempotentAsync(
            harness.Plugin,
            new RegistrarEmailForwardingRuleContext(
                CentralNicHarness.Connection(),
                Domain,
                new RegistrarEmailForwardingRule("info", "ada@example.org")));

        Assert.Equal("ada@example.org", harness.Server.MailForwards["info@example.com"]);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.AddMailForward));
    }

    /// <summary>
    /// A rule's destination is changed by deleting and adding it; the same destination again is applied.
    /// </summary>
    [Fact]
    public async Task UpdateEmailForwardingRuleAsync_ChangesTheDestination()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);
        harness.Server.MailForwards["info@example.com"] = "old@example.org";
        var context = new RegistrarEmailForwardingRuleContext(
            CentralNicHarness.Connection(),
            Domain,
            new RegistrarEmailForwardingRule("info@example.com", "new@example.org"));

        var first = await harness.Plugin.UpdateEmailForwardingRuleAsync(context, default);
        var second = await harness.Plugin.UpdateEmailForwardingRuleAsync(context, default);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal("new@example.org", harness.Server.MailForwards["info@example.com"]);
    }

    /// <summary>A rule is deleted once; a rule already gone is applied.</summary>
    [Fact]
    public async Task DeleteEmailForwardingRuleAsync_DeletesOnce()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);
        harness.Server.MailForwards["info@example.com"] = "ada@example.org";

        await RegistrarContract.AssertDeleteEmailForwardingRuleIsIdempotentAsync(
            harness.Plugin,
            new RegistrarEmailForwardingRemovalContext(CentralNicHarness.Connection(), Domain, "info"));

        Assert.Empty(harness.Server.MailForwards);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.DeleteMailForward));
    }

    /// <summary>The API has no forwarding switch, so the switch is not supported and nothing is sent.</summary>
    [Fact]
    public async Task SetEmailForwardingAsync_IsNotSupported()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.SetEmailForwardingAsync(
            new RegistrarFlagContext(CentralNicHarness.Connection(), Domain, true),
            default);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }
}
