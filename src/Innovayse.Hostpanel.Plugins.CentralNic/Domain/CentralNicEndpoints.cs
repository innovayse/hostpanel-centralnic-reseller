using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// The documented addresses of the CentralNic Reseller HTTP API (kb.centralnicreseller.com, "Hypertext Transfer
/// Protocol Socket"), so no other place names a host.
/// </summary>
internal static class CentralNicEndpoints
{
    /// <summary>The host of the live system.</summary>
    public const string LiveHost = "api.rrpproxy.net";

    /// <summary>The host of the OT&amp;E test system.</summary>
    public const string OteHost = "api-ote.rrpproxy.net";

    /// <summary>The path every command is sent to.</summary>
    public const string CallPath = "/api/call";

    /// <summary>The value of <c>s_opmode</c> that marks a call for the OT&amp;E system.</summary>
    public const string OteOperationMode = "OTE";

    /// <summary>Gets the host of an environment.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The host name.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="environment"/> is not a defined value.</exception>
    public static string HostOf(CentralNicEnvironment environment)
    {
        return environment switch
        {
            CentralNicEnvironment.Live => LiveHost,
            CentralNicEnvironment.Ote => OteHost,
            _ => throw new ArgumentOutOfRangeException(nameof(environment), environment, "Not an environment."),
        };
    }
}
