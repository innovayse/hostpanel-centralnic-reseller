using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// Reads a date property. The command pages type dates as "(DATE)" only; the one explicit format the documentation
/// shows is <c>YYYY-MM-DDTHH:MM:SS</c>. The space-separated form, with and without a tenth of a second, is accepted as
/// well; which one the live system writes is listed in the README under the assumptions to verify in OT&amp;E.
/// </summary>
internal static class CentralNicDates
{
    /// <summary>The exact formats accepted, all read as UTC.</summary>
    private static readonly string[] Formats =
    [
        "yyyy-MM-dd'T'HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss.f",
        "yyyy-MM-dd",
    ];

    /// <summary>Parses a date property.</summary>
    /// <param name="text">The property value, or null when the property is missing.</param>
    /// <returns>The moment in UTC, or null when the text is missing or in none of the formats.</returns>
    public static DateTimeOffset? Parse(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var parsed = DateTime.TryParseExact(
            text.Trim(),
            Formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out var value);
        return parsed ? new DateTimeOffset(value, TimeSpan.Zero) : null;
    }
}
