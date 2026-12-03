namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>Checks and compares the nameserver lists of a domain.</summary>
internal static class CentralNicNameservers
{
    /// <summary>Normalizes a list of nameservers: each a valid host name, in lower case, without duplicates.</summary>
    /// <param name="nameservers">The nameservers as the host passed them.</param>
    /// <returns>The list in the given order, or null when one is not a host name or there are more than 13.</returns>
    public static IReadOnlyList<string>? Normalize(IReadOnlyList<string> nameservers)
    {
        var normalized = new List<string>();
        foreach (var nameserver in nameservers)
        {
            var host = CentralNicDomainName.Normalize(nameserver);
            if (host is null)
            {
                return null;
            }

            if (!normalized.Contains(host, StringComparer.Ordinal))
            {
                normalized.Add(host);
            }
        }

        return normalized.Count <= CentralNicLimits.MaxNameservers ? normalized : null;
    }

    /// <summary>Tells whether two normalized lists hold the same nameservers, in any order.</summary>
    /// <param name="left">One list.</param>
    /// <param name="right">The other list.</param>
    /// <returns>True when they hold the same hosts.</returns>
    public static bool SameSet(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        return left.Count == right.Count && left.All(host => right.Contains(host, StringComparer.Ordinal));
    }
}
