namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Configuration;

/// <summary>
/// The return codes the plugin acts on by name, from the documented list (kb.centralnicreseller.com/api/return-codes).
/// The full mapping to a failure is in <c>Mapping/CentralNicFailures</c>.
/// </summary>
internal static class CentralNicReturnCodes
{
    /// <summary>Command completed successfully.</summary>
    public const int Success = 200;

    /// <summary>Domain name available.</summary>
    public const int DomainAvailable = 210;

    /// <summary>Domain name not available.</summary>
    public const int DomainNotAvailable = 211;

    /// <summary>The lowest code of a temporary failure; the result is not known and the call may be repeated.</summary>
    public const int FirstTemporary = 400;

    /// <summary>The highest code of a temporary failure.</summary>
    public const int LastTemporary = 499;

    /// <summary>Abuse detected; the account is locked for a few minutes.</summary>
    public const int AbuseDetected = 422;

    /// <summary>Server is closing the connection; open a new one.</summary>
    public const int ServerClosing = 520;

    /// <summary>Too many open sessions.</summary>
    public const int TooManySessions = 521;

    /// <summary>The lowest code of a success.</summary>
    public const int FirstSuccess = 200;

    /// <summary>The highest code of a success.</summary>
    public const int LastSuccess = 299;
}
