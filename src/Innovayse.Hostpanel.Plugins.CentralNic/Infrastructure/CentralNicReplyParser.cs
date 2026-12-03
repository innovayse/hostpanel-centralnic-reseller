using System.Globalization;
using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure;

/// <summary>
/// Reads the plain text reply block of the HTTP API. Each line is <c>key = value</c>; <c>code</c> carries the return
/// code and <c>property[NAME][index]</c> a property value. Lines without an equals sign, such as <c>[RESPONSE]</c> and
/// <c>EOF</c>, and the <c>description</c>, which can echo what was sent, are ignored. This follows the line rule of the
/// vendor's own SDK parser.
/// </summary>
internal static partial class CentralNicReplyParser
{
    /// <summary>The key of the return code.</summary>
    private const string CodeKey = "code";

    /// <summary>
    /// The largest index of a property row the plugin keeps, so a hostile index cannot exhaust memory.
    /// </summary>
    private const int MaxIndex = 100_000;

    /// <summary>One line of the block: the key and the value around the first equals sign.</summary>
    /// <returns>The pattern, capturing the key and the value.</returns>
    [GeneratedRegex(@"^([^=]*[^\t= ])[\t ]*=[\t ]*(.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Line();

    /// <summary>A property key, capturing the name and the index.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^property\[([^\]]+)\]\[(\d{1,6})\]$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex PropertyKey();

    /// <summary>Reads a reply block.</summary>
    /// <param name="body">The body of the answer.</param>
    /// <returns>The reply, or null when the body carries no readable return code.</returns>
    public static CentralNicReply? Parse(string body)
    {
        int? code = null;
        var rows = new Dictionary<string, SortedDictionary<int, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in body.Split('\n'))
        {
            var match = Line().Match(raw.TrimEnd('\r').TrimStart());
            if (!match.Success)
            {
                continue;
            }

            var key = match.Groups[1].Value;
            var value = match.Groups[2].Value;
            if (string.Equals(key, CodeKey, StringComparison.OrdinalIgnoreCase))
            {
                code = int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var read)
                    ? read
                    : null;
                continue;
            }

            var property = PropertyKey().Match(key);
            if (!property.Success)
            {
                continue;
            }

            var index = int.Parse(property.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture);
            if (index > MaxIndex)
            {
                continue;
            }

            var name = property.Groups[1].Value.Trim();
            if (!rows.TryGetValue(name, out var values))
            {
                values = new SortedDictionary<int, string>();
                rows[name] = values;
            }

            values[index] = value;
        }

        if (code is null)
        {
            return null;
        }

        var properties = rows.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<string>)pair.Value.Values.ToList(),
            StringComparer.OrdinalIgnoreCase);
        return new CentralNicReply(code.Value, properties);
    }
}
