using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Application;

/// <summary>
/// The phone and fax numbers of a contact reach AddContact in the <c>+CC.NNNN</c> form the API requires, and a repeat of
/// a contact change is still recognized when the host stores the number with other punctuation.
/// </summary>
public sealed class CentralNicContactPhoneTests
{
    /// <summary>The domain the contact tests use.</summary>
    private const string Name = "example.com";

    /// <summary>A registration with the host's parsed number sends it as <c>+CC.NNNN</c>, not the stored text.</summary>
    [Fact]
    public async Task RegisterAsync_ParsedPhone_IsSentInEppForm()
    {
        var harness = new CentralNicHarness();
        var contact = CentralNicHarness.Contact() with { Phone = "(+374) 10 123 456" };
        contact = contact with { PhoneNumber = RegistrarPhone.Create(374, "10123456") };

        var result = await harness.Plugin.RegisterAsync(Registration(contact), default);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var add = harness.Server.Requests.First(call => call.Command == CentralNicCommands.AddContact);
        Assert.Equal("+374.10123456", add.Field("phone"));
    }

    /// <summary>A contact without a parsed number keeps its stored text, and a fax number is sent in the same form.</summary>
    [Fact]
    public async Task RegisterAsync_NoParsedPhone_KeepsTheStoredTextAndSendsTheFax()
    {
        var harness = new CentralNicHarness();
        var contact = CentralNicHarness.Contact() with { FaxNumber = RegistrarPhone.Create(1, "5550199") };

        await harness.Plugin.RegisterAsync(Registration(contact), default);

        var add = harness.Server.Requests.First(call => call.Command == CentralNicCommands.AddContact);
        Assert.Equal("+1.5550100", add.Field("phone"));
        Assert.Equal("+1.5550199", add.Field("fax"));
    }

    /// <summary>The same contact set twice is applied, though the host's text differs from the registrar's form.</summary>
    [Fact]
    public async Task SetContactAsync_PhoneWithOtherPunctuation_RepeatIsAlreadyApplied()
    {
        var harness = new CentralNicHarness();
        harness.Hold(Name);
        var contact = CentralNicHarness.Contact("new@example.org") with
        {
            Phone = "+374 (10) 123-456",
            PhoneNumber = RegistrarPhone.Create(374, "10123456"),
        };
        var context = new RegistrarContactContext(
            CentralNicHarness.Connection(),
            new RegistrarDomain(Name, Name),
            contact);

        var first = await harness.Plugin.SetContactAsync(context, default);
        var second = await harness.Plugin.SetContactAsync(context, default);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(1, harness.Server.Count(CentralNicCommands.ModifyDomain));
    }

    /// <summary>Builds a registration of the domain for a contact.</summary>
    /// <param name="contact">The contact.</param>
    /// <returns>The context.</returns>
    private static RegistrarRegisterContext Registration(RegistrarContact contact)
    {
        return new RegistrarRegisterContext(
            CentralNicHarness.Connection(),
            Name,
            1,
            false,
            true,
            ["ns1.example.net", "ns2.example.net"],
            contact);
    }
}
