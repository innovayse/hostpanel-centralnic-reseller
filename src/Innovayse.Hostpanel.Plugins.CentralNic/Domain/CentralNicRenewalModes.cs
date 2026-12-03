namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// The renewal modes the plugin sets with SetDomainRenewalMode, as documented (DEFAULT, AUTORENEW, AUTOEXPIRE,
/// AUTODELETE, RENEWONCE). The plugin sets only the two that answer the auto-renew switch.
/// </summary>
internal static class CentralNicRenewalModes
{
    /// <summary>The domain is renewed automatically at expiry.</summary>
    public const string AutoRenew = "AUTORENEW";

    /// <summary>The domain expires at the end of its period unless it is renewed explicitly.</summary>
    public const string AutoExpire = "AUTOEXPIRE";

    /// <summary>Gets the mode that answers the auto-renew switch.</summary>
    /// <param name="enabled">Whether auto-renew is wanted.</param>
    /// <returns><see cref="AutoRenew"/> or <see cref="AutoExpire"/>.</returns>
    public static string For(bool enabled)
    {
        return enabled ? AutoRenew : AutoExpire;
    }
}
