namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>The limits the plugin applies itself, so a bad input is refused before anything is sent.</summary>
internal static class CentralNicLimits
{
    /// <summary>The fewest years a registration, a transfer or a renewal may cover.</summary>
    public const int MinYears = 1;

    /// <summary>
    /// The most years a registration, a transfer or a renewal may cover; registries sell ten at most.
    /// </summary>
    public const int MaxYears = 10;

    /// <summary>The fewest nameservers a registration needs: AddDomain requires nameserver0 and nameserver1.</summary>
    public const int MinNameservers = 2;

    /// <summary>The most nameservers a domain may have: the commands take nameserver0 to nameserver12.</summary>
    public const int MaxNameservers = 13;

    /// <summary>The longest domain name, in characters, without a trailing dot.</summary>
    public const int MaxNameLength = 253;

    /// <summary>The longest label of a domain name, in characters.</summary>
    public const int MaxLabelLength = 63;

    /// <summary>The longest login or password the plugin sends, in characters.</summary>
    public const int MaxCredentialLength = 256;

    /// <summary>The domains the connection test lists, which is enough to prove the login works.</summary>
    public const int ConnectionProbeSize = 1;

    /// <summary>The number of years the price list answers: the zone list states one-year fees.</summary>
    public const int PriceYears = 1;

    /// <summary>The most bytes of one answer the plugin reads; the zone list of an account stays well below.</summary>
    public const int MaxResponseBytes = 8 * 1024 * 1024;

    /// <summary>The longest a whole call may take, from the request to the last byte of the answer.</summary>
    public static readonly TimeSpan ResponseDeadline = TimeSpan.FromSeconds(60);
}
