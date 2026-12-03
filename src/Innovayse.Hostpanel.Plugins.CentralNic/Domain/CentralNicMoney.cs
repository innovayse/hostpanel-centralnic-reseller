using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>Reads an amount the API writes, exactly, in the one place money is converted.</summary>
internal static class CentralNicMoney
{
    /// <summary>Parses an amount written with a dot as the decimal separator.</summary>
    /// <param name="text">The property value, or null.</param>
    /// <returns>The exact amount, or null when the text is missing, not a number, or negative.</returns>
    public static decimal? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var parsed = decimal.TryParse(
            text.Trim(),
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out var amount);
        return parsed ? amount : null;
    }

    /// <summary>Tells whether a text is an ISO 4217 currency code.</summary>
    /// <param name="text">The text.</param>
    /// <returns>True for three upper case ASCII letters.</returns>
    public static bool IsCurrency(string? text)
    {
        return text is { Length: 3 } && text.All(char.IsAsciiLetterUpper);
    }
}
