using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.CentralNic.Application;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Application;

/// <summary>The connection test with the saved credentials, and the status the Integrations page shows.</summary>
public sealed class CentralNicConnectionTestTests
{
    /// <summary>The saved login works: connected, with the number of domains of the account.</summary>
    [Fact]
    public async Task TestConnectionAsync_ValidLogin_IsConnected()
    {
        var harness = new CentralNicHarness();
        harness.Hold("example.com");

        var result = await RegistrarContract.AssertTestConnectionAnswersAsync(
            harness.Plugin,
            new RegistrarTestConnectionContext(CentralNicHarness.Connection()));

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
        Assert.Equal(1, result.AccountCount);
        Assert.Equal(CentralNicCommands.QueryDomainList, Assert.Single(harness.Server.Requests).Command);
    }

    /// <summary>A wrong password (530) is an authentication failure.</summary>
    [Fact]
    public async Task TestConnectionAsync_WrongPassword_FailsAuthentication()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(CentralNicHarness.Connection(password: "wrong")),
            default);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
    }

    /// <summary>A caller address the account does not allow (535) is an authentication failure too.</summary>
    [Fact]
    public async Task TestConnectionAsync_AddressNotAllowed_FailsAuthentication()
    {
        var harness = new CentralNicHarness();
        harness.Server.Answer(CentralNicCommands.QueryDomainList, 535);

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(CentralNicHarness.Connection()),
            default);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
    }

    /// <summary>A missing password is not configured, and nothing is sent.</summary>
    [Fact]
    public async Task TestConnectionAsync_MissingPassword_IsNotConfigured()
    {
        var harness = new CentralNicHarness();

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(
                new RegistrarConnection(CentralNicHarness.Login, null, null, null, false)),
            default);

        Assert.Equal(PanelConnectionOutcome.NotConfigured, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>An API that answers a temporary failure is unreachable, not an exception.</summary>
    [Fact]
    public async Task TestConnectionAsync_TemporaryFailure_IsUnreachable()
    {
        var harness = new CentralNicHarness();
        harness.Server.Answer(CentralNicCommands.QueryDomainList, 421);

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(CentralNicHarness.Connection()),
            default);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
    }

    /// <summary>
    /// The status check tests the saved settings on the OT&amp;E system and names it, without a secret.
    /// </summary>
    [Fact]
    public async Task GetStatusAsync_TestsTheSavedSettings()
    {
        var server = new FakeCentralNicServer(CentralNicHarness.Login, CentralNicHarness.Password);
        var prefix = $"integration:{CentralNicRegistrarPlugin.PluginId}:";
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{prefix}{CentralNicConfigKeys.Login}"] = CentralNicHarness.Login,
                [$"{prefix}{CentralNicConfigKeys.Password}"] = CentralNicHarness.Password,
                [$"{prefix}{CentralNicConfigKeys.TestMode}"] = "true",
            })
            .Build();
        var plugin = new CentralNicRegistrarPlugin(
            configuration,
            new RecordingLogger<CentralNicRegistrarPlugin>(),
            new FakeTransport(server),
            new InMemoryPluginStore(),
            CentralNicHarness.Deadline,
            new FakeTimeProvider(CentralNicHarness.Now));

        var status = await plugin.GetStatusAsync(default);

        Assert.Equal(PluginHealth.Healthy, status.Health);
        Assert.Contains("OT&E", status.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(CentralNicHarness.Password, status.Detail, StringComparison.Ordinal);
        Assert.Equal("api-ote.rrpproxy.net", Assert.Single(server.Requests).Uri.Host);
    }
}
