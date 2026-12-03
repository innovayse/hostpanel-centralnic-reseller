using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Application;

/// <summary>Transfer in, its cancellation, the check on a pending order, and renewal.</summary>
public sealed class CentralNicTransferAndRenewalTests
{
    /// <summary>The authorization code the fake accepts. Made up.</summary>
    private const string TransferCode = "Transfer-Code-0001";

    /// <summary>Builds a transfer of a name with a code.</summary>
    /// <param name="name">The name.</param>
    /// <param name="code">The authorization code.</param>
    /// <returns>The context.</returns>
    private static RegistrarTransferContext Transfer(string name, string code = TransferCode)
    {
        return new RegistrarTransferContext(
            CentralNicHarness.Connection(),
            name,
            code,
            false,
            CentralNicHarness.Contact());
    }

    /// <summary>A transfer is requested with the code and answered as an order that needs polling.</summary>
    [Fact]
    public async Task TransferAsync_RequestsTheTransfer()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.TransferAsync(Transfer("example.com"), default);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.True(result.Value?.RequiresPolling);
        var request = harness.Server.Requests.Single(call => call.Command == CentralNicCommands.TransferDomain);
        Assert.Equal("REQUEST", request.Field("action"));
        Assert.Equal(TransferCode, request.Field("auth"));
    }

    /// <summary>A refused authorization code (541) is answered as an invalid EPP code.</summary>
    [Fact]
    public async Task TransferAsync_WrongCode_IsRefusedAsInvalidCode()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.TransferAsync(Transfer("example.com", "wrong-code"), default);

        Assert.Equal(RegistrarRefusalReason.EppCodeInvalid, result.Reason);
    }

    /// <summary>
    /// Repeated transfers satisfy the SDK contract: the pending transfer is found, one request is sent.
    /// </summary>
    [Fact]
    public async Task TransferAsync_Repeated_MeetsTheContract()
    {
        var harness = new CentralNicHarness();

        await RegistrarContract.AssertTransferIsIdempotentAsync(harness.Plugin, Transfer("example.com"));

        Assert.Equal(1, harness.Server.Count(CentralNicCommands.TransferDomain));
    }

    /// <summary>A pending transfer makes the order check answer polling; a completed one answers active.</summary>
    [Fact]
    public async Task CheckDomainActiveAsync_FollowsTheTransfer()
    {
        var harness = new CentralNicHarness();
        await harness.Plugin.TransferAsync(Transfer("example.com"), default);

        var pending = await harness.Plugin.CheckDomainActiveAsync(CentralNicHarness.ContextOf("example.com"), default);
        harness.Server.PendingTransfers.Clear();
        harness.Hold("example.com");
        var done = await harness.Plugin.CheckDomainActiveAsync(CentralNicHarness.ContextOf("example.com"), default);

        Assert.True(pending.Value?.RequiresPolling);
        Assert.False(done.Value?.RequiresPolling);
    }

    /// <summary>
    /// A pending transfer is cancelled once; a repeat finds no pending transfer but the plugin's record of the cancel,
    /// and answers applied without sending the cancel again.
    /// </summary>
    [Fact]
    public async Task CancelTransferAsync_CancelsOnceThenAlreadyApplied()
    {
        var harness = new CentralNicHarness();
        harness.Server.PendingTransfers.Add("example.com");

        var first = await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);
        var second = await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.TransferDomain));
    }

    /// <summary>A cancel of a transfer that was never pending and never cancelled here stays not found.</summary>
    [Fact]
    public async Task CancelTransferAsync_WithoutPendingTransferOrRecord_IsNotFound()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
        Assert.Equal(0, harness.Server.Count(CentralNicCommands.TransferDomain));
    }

    /// <summary>The record belongs to one order: another order reference for the same domain is not found.</summary>
    [Fact]
    public async Task CancelTransferAsync_OfAnotherOrder_IsNotFound()
    {
        var harness = new CentralNicHarness();
        harness.Server.PendingTransfers.Add("example.com");
        await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);

        var other = new RegistrarDomainContext(
            CentralNicHarness.Connection(),
            new RegistrarDomain("example.com", "another-order"));
        var result = await harness.Plugin.CancelTransferAsync(other, default);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
    }

    /// <summary>A cancel the API refuses leaves no record, so a later repeat with none pending is not found.</summary>
    [Fact]
    public async Task CancelTransferAsync_RefusedByTheApi_LeavesNoRecord()
    {
        var harness = new CentralNicHarness();
        harness.Server.PendingTransfers.Add("example.com");
        harness.Server.CancelRefusalCode = 532;

        var refused = await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);
        harness.Server.PendingTransfers.Clear();
        var repeat = await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);

        Assert.Equal(PanelOperationOutcome.Refused, refused.Outcome);
        Assert.Equal(PanelOperationOutcome.NotFound, repeat.Outcome);
    }

    /// <summary>The record is kept in the plugin's store under a digest, never under the domain or the login.</summary>
    [Fact]
    public async Task CancelTransferAsync_KeysTheRecordByADigest()
    {
        var store = new InMemoryPluginStore();
        var harness = new CentralNicHarness(store);
        harness.Server.PendingTransfers.Add("example.com");

        await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);

        var key = Assert.Single(await store.ListKeysAsync(string.Empty, PluginStoreLimits.MaxListLimit, default));
        Assert.Matches("^centralnic:transfer-cancel:[0-9a-f]{64}$", key);
    }

    /// <summary>With the advanced store the record expires after the retention; a repeat is then not found.</summary>
    [Fact]
    public async Task CancelTransferAsync_AfterTheRecordExpires_IsNotFound()
    {
        var store = new InMemoryPluginStore();
        var harness = new CentralNicHarness(store);
        harness.Server.PendingTransfers.Add("example.com");
        await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);

        await store.AdvanceAsync(PluginStoreLimits.MaxTimeToLive + TimeSpan.FromSeconds(1));
        var result = await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
    }

    /// <summary>
    /// With a plain store a repeat is applied inside the retention and not found after it, measured on the plugin's
    /// clock, and the aged record is removed.
    /// </summary>
    [Fact]
    public async Task CancelTransferAsync_WithAPlainStore_AgesTheRecordOnTheClock()
    {
        var store = new PlainPluginStore();
        var harness = new CentralNicHarness(store);
        harness.Server.PendingTransfers.Add("example.com");
        await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);

        var repeat = await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);
        harness.Time.Advance(PluginStoreLimits.MaxTimeToLive);
        var late = await harness.Plugin.CancelTransferAsync(CentralNicHarness.ContextOf("example.com"), default);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, repeat.Outcome);
        Assert.Equal(PanelOperationOutcome.NotFound, late.Outcome);
        Assert.Empty(store.Values);
    }

    /// <summary>A renewal sends the current expiry year and answers the new expiry.</summary>
    [Fact]
    public async Task RenewAsync_SendsTheCurrentExpiryYear()
    {
        var harness = new CentralNicHarness();
        var held = harness.Hold("example.com");
        var before = held.ExpiresAt;

        var result = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(
                CentralNicHarness.Connection(),
                new RegistrarDomain("example.com", "example.com"),
                2,
                before),
            default);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(before.AddYears(2), result.Value?.ExpiresAt);
        var request = harness.Server.Requests.Single(call => call.Command == CentralNicCommands.RenewDomain);
        Assert.Equal("2027", request.Field("expiration"));
        Assert.Equal("2", request.Field("period"));
    }

    /// <summary>
    /// The renewal takes effect but its answer is lost; the retry sees the later expiry and answers applied, so the
    /// domain is renewed once.
    /// </summary>
    [Fact]
    public async Task RenewAsync_RetryAfterLostAnswer_DoesNotRenewTwice()
    {
        var harness = new CentralNicHarness();
        var held = harness.Hold("example.com");
        var context = new RegistrarRenewContext(
            CentralNicHarness.Connection(),
            new RegistrarDomain("example.com", "example.com"),
            1,
            held.ExpiresAt);
        harness.Server.DropAnswerOf(CentralNicCommands.RenewDomain);

        await Assert.ThrowsAsync<CentralNicUnavailableException>(() => harness.Plugin.RenewAsync(context, default));
        var retry = await harness.Plugin.RenewAsync(context, default);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, retry.Outcome);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.RenewDomain));
    }

    /// <summary>Repeated renewals satisfy the SDK contract.</summary>
    [Fact]
    public async Task RenewAsync_Repeated_MeetsTheContract()
    {
        var harness = new CentralNicHarness();
        var held = harness.Hold("example.com");

        await RegistrarContract.AssertRenewIsIdempotentAsync(
            harness.Plugin,
            new RegistrarRenewContext(
                CentralNicHarness.Connection(),
                new RegistrarDomain("example.com", "example.com"),
                1,
                held.ExpiresAt));

        Assert.Equal(1, harness.Server.Count(CentralNicCommands.RenewDomain));
    }

    /// <summary>A renewal of a domain the account does not hold is not found.</summary>
    [Fact]
    public async Task RenewAsync_UnknownDomain_IsNotFound()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(
                CentralNicHarness.Connection(),
                new RegistrarDomain("example.com", "example.com"),
                1,
                null),
            default);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
    }
}
