using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// Checks and normalizes a domain or host name before it is sent, so a malformed name is refused without a call and an
/// internationalized name is sent in its ASCII form.
/// </summary>
internal static class CentralNicDomainName
{
    /// <summary>The mapping of internationalized names to their ASCII (punycode) form.</summary>
    private static readonly IdnMapping Idn = new() { AllowUnassigned = false, UseStd3AsciiRules = true };

    /// <summary>Normalizes a name: trimmed, without a trailing dot, in ASCII and lower case.</summary>
    /// <param name="name">The name as the host passed it.</param>
    /// <returns>The normalized name, or null when it is not a name with at least two valid labels.</returns>
    public static string? Normalize(string? name)
    {
        var trimmed = name?.Trim().TrimEnd('.');
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        string ascii;
        try
        {
            ascii = Idn.GetAscii(trimmed).ToLowerInvariant();
        }
        catch (ArgumentException)
        {
            // The mapping refuses a name with an empty, too long or forbidden label: that name is not sendable.
            return null;
        }

        var labels = ascii.Split('.');
        var valid = ascii.Length <= CentralNicLimits.MaxNameLength
            && labels.Length >= 2
            && labels.All(IsLabel);
        return valid ? ascii : null;
    }

    /// <summary>Gets the top level domain of a normalized name, as the price list names a zone.</summary>
    /// <param name="name">The normalized name.</param>
    /// <returns>The part after the first label, for example <c>com</c> or <c>co.uk</c>.</returns>
    public static string ZoneOf(string name)
    {
        var dot = name.IndexOf('.', StringComparison.Ordinal);
        return dot < 0 ? name : name[(dot + 1)..];
    }

    /// <summary>Tells whether a text is one label of a host name.</summary>
    /// <param name="label">The label.</param>
    /// <returns>True for 1 to 63 letters, digits and inner hyphens.</returns>
    private static bool IsLabel(string label)
    {
        return label.Length is >= 1 and <= CentralNicLimits.MaxLabelLength
            && label.All(character => char.IsAsciiLetterOrDigit(character) || character == '-')
            && label[0] != '-'
            && label[^1] != '-';
    }
}
