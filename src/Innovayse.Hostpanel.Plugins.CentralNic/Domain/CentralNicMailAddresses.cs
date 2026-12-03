namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// Builds the addresses of a forwarding. AddMailFwd documents <c>FROM</c> as the "email address to be forwarded", so a
/// mailbox name the host passes is completed with the domain.
/// </summary>
internal static class CentralNicMailAddresses
{
    /// <summary>The separator of the local part and the domain.</summary>
    private const char At = '@';

    /// <summary>Builds the full source address of a forwarding on a domain.</summary>
    /// <param name="source">The address or mailbox name as the host stores it.</param>
    /// <param name="domain">The normalized domain name.</param>
    /// <returns>
    /// The full address in lower case, or null when the source is empty, holds a white space or a control character, or
    /// is an address on another domain.
    /// </returns>
    public static string? SourceOf(string source, string domain)
    {
        var trimmed = source.Trim().ToLowerInvariant();
        if (trimmed.Length == 0 || trimmed.Any(character => char.IsWhiteSpace(character) || char.IsControl(character)))
        {
            return null;
        }

        var at = trimmed.IndexOf(At, StringComparison.Ordinal);
        if (at < 0)
        {
            return trimmed + At + domain;
        }

        var local = trimmed[..at];
        var host = trimmed[(at + 1)..];
        return local.Length > 0 && host == domain ? trimmed : null;
    }

    /// <summary>Checks a destination address.</summary>
    /// <param name="destination">The destination as the host passed it.</param>
    /// <returns>The trimmed address, or null when it is not one address with a local part and a domain.</returns>
    public static string? DestinationOf(string destination)
    {
        var trimmed = destination.Trim();
        var at = trimmed.IndexOf(At, StringComparison.Ordinal);
        var valid = at > 0
            && at == trimmed.LastIndexOf(At)
            && CentralNicDomainName.Normalize(trimmed[(at + 1)..]) is not null
            && !trimmed.Any(character => char.IsWhiteSpace(character) || char.IsControl(character) || character == ',');
        return valid ? trimmed : null;
    }
}
