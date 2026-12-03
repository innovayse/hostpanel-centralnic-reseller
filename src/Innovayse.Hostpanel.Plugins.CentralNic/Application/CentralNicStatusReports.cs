using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// Turns a connection test into the status the Integrations page shows, without a secret or a vendor word.
/// </summary>
internal static class CentralNicStatusReports
{
    /// <summary>Builds the status of a connection test.</summary>
    /// <param name="test">The test.</param>
    /// <param name="testMode">Whether the OT&amp;E system was tested.</param>
    /// <returns>The status.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The outcome of the test is not a defined value.</exception>
    public static PluginStatusReport From(PanelConnectionTestResult test, bool testMode)
    {
        var system = testMode ? "the OT&E test system" : "the live system";
        return test.Outcome switch
        {
            PanelConnectionOutcome.Connected => new PluginStatusReport(
                PluginHealth.Healthy,
                $"Connected to {system} of CentralNic Reseller."),
            PanelConnectionOutcome.NotConfigured => new PluginStatusReport(
                PluginHealth.Unavailable,
                "The API login or password is missing or not usable."),
            PanelConnectionOutcome.AuthenticationFailed => new PluginStatusReport(
                PluginHealth.Unavailable,
                $"CentralNic Reseller refused the login on {system}, or this server's address is not allowed."),
            PanelConnectionOutcome.Unreachable => new PluginStatusReport(
                PluginHealth.Degraded,
                $"CentralNic Reseller could not be reached on {system}."),
            _ => throw new ArgumentOutOfRangeException(nameof(test), test.Outcome, "Not a connection outcome."),
        };
    }
}
