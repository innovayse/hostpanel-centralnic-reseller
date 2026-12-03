using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Application;

/// <summary>The read promises of the SDK's <see cref="RegistrarContract"/>, run against the fake API.</summary>
public sealed class CentralNicRegistrarContractTests
{
    /// <summary>Every read of a domain the account holds answers a value.</summary>
    [Fact]
    public async Task Reads_OfAHeldDomain_AnswerValues()
    {
        var harness = new CentralNicHarness();
        harness.Hold("example.com");

        await RegistrarContract.AssertReadsAnswerValuesAsync(
            harness.Plugin,
            CentralNicHarness.ContextOf("example.com"));
    }

    /// <summary>A transfer cancel answers applied on every repeat, as the SDK contract asks.</summary>
    [Fact]
    public async Task CancelTransfer_IsIdempotent()
    {
        var harness = new CentralNicHarness();
        harness.Server.PendingTransfers.Add("example.com");

        var first = await RegistrarContract.AssertCancelTransferIsIdempotentAsync(
            harness.Plugin,
            CentralNicHarness.ContextOf("example.com"));

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
    }

    /// <summary>Every operation on a domain the account does not hold answers not found.</summary>
    [Fact]
    public async Task Operations_OnAnUnknownDomain_AreNotFound()
    {
        var harness = new CentralNicHarness();

        await RegistrarContract.AssertUnknownDomainIsNotFoundAsync(
            harness.Plugin,
            CentralNicHarness.ContextOf("unknown.com"));
    }
}
