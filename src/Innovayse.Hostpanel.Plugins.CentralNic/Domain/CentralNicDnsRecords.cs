using System.Globalization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// Writes and reads the resource record lines of the KeyDNS commands. The documented format is
/// <c>name [TTL] IN TYPE rdata</c> (kb.centralnicreseller.com, "DNS automation"), for example
/// <c>@ IN A 192.0.2.1</c> or <c>example.com. 28800 IN MX 10 mail.example.com.</c>.
/// </summary>
internal static class CentralNicDnsRecords
{
    /// <summary>The class word of every record.</summary>
    private const string ClassIn = "IN";

    /// <summary>The name of the zone apex.</summary>
    private const string Apex = "@";

    /// <summary>The quote that delimits a text value.</summary>
    private const char Quote = '"';

    /// <summary>The record types the plugin reads and writes, by their exact word.</summary>
    private static readonly Dictionary<string, RegistrarDnsRecordType> Types = new(StringComparer.Ordinal)
    {
        ["A"] = RegistrarDnsRecordType.A,
        ["AAAA"] = RegistrarDnsRecordType.Aaaa,
        ["CNAME"] = RegistrarDnsRecordType.Cname,
        ["MX"] = RegistrarDnsRecordType.Mx,
        ["TXT"] = RegistrarDnsRecordType.Txt,
        ["NS"] = RegistrarDnsRecordType.Ns,
        ["SRV"] = RegistrarDnsRecordType.Srv,
        ["CAA"] = RegistrarDnsRecordType.Caa,
    };

    /// <summary>Writes the line of a record.</summary>
    /// <param name="record">The record; its host is relative to the zone.</param>
    /// <returns>The line, or null when the record cannot be written: a negative TTL, a missing or extra priority, an
    /// empty value or host, a line break in a value, or an undefined type.</returns>
    public static string? Format(RegistrarDnsRecord record)
    {
        var word = WordOf(record.Type);
        var host = record.Host.Trim();
        var value = record.Value.Trim();
        var needsPriority = record.Type is RegistrarDnsRecordType.Mx or RegistrarDnsRecordType.Srv;
        if (word is null
            || record.Ttl < 0
            || host.Length == 0
            || value.Length == 0
            || host.Any(char.IsWhiteSpace)
            || value.Any(char.IsControl)
            || needsPriority != record.Priority.HasValue
            || record.Priority < 0)
        {
            return null;
        }

        var rdata = record.Type == RegistrarDnsRecordType.Txt ? QuoteText(value) : value;
        var priority = needsPriority
            ? record.Priority.GetValueOrDefault().ToString(CultureInfo.InvariantCulture) + " "
            : string.Empty;
        return string.Join(
            ' ',
            host,
            record.Ttl.ToString(CultureInfo.InvariantCulture),
            ClassIn,
            word,
            priority + rdata);
    }

    /// <summary>Reads a line the API answered.</summary>
    /// <param name="line">The line.</param>
    /// <param name="zone">The normalized zone name, to make an absolute owner name relative.</param>
    /// <returns>The record, or null for a type the host does not manage (SOA among others) or a line that does not
    /// follow the format.</returns>
    public static CentralNicZoneRecord? Parse(string line, string zone)
    {
        var tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 3)
        {
            return null;
        }

        var index = 1;
        var ttl = 0;
        if (int.TryParse(tokens[index], NumberStyles.None, CultureInfo.InvariantCulture, out var readTtl))
        {
            ttl = readTtl;
            index++;
        }

        if (index < tokens.Length && string.Equals(tokens[index], ClassIn, StringComparison.Ordinal))
        {
            index++;
        }

        if (index >= tokens.Length - 1 || !Types.TryGetValue(tokens[index], out var type))
        {
            return null;
        }

        var rdata = tokens[(index + 1)..];
        var record = Build(type, HostOf(tokens[0], zone), rdata, ttl);
        return record is null ? null : new CentralNicZoneRecord(record, line.Trim());
    }

    /// <summary>
    /// Tells whether two records are the same record: the same type, host and value, and the same priority when the
    /// type has one. Host names compare without regard to case and to a trailing dot.
    /// </summary>
    /// <param name="left">One record.</param>
    /// <param name="right">The other record.</param>
    /// <returns>True when they are the same record.</returns>
    public static bool SameRecord(RegistrarDnsRecord left, RegistrarDnsRecord right)
    {
        return left.Type == right.Type
            && string.Equals(left.Host.Trim(), right.Host.Trim(), StringComparison.OrdinalIgnoreCase)
            && SameValue(left.Type, left.Value, right.Value)
            && left.Priority == right.Priority;
    }

    /// <summary>Tells whether two records are the same and carry the same time to live.</summary>
    /// <param name="left">One record.</param>
    /// <param name="right">The other record.</param>
    /// <returns>True when they are the same record with the same TTL.</returns>
    public static bool SameRecordAndTtl(RegistrarDnsRecord left, RegistrarDnsRecord right)
    {
        return SameRecord(left, right) && left.Ttl == right.Ttl;
    }

    /// <summary>Compares two values of a type.</summary>
    /// <param name="type">The record type.</param>
    /// <param name="left">One value.</param>
    /// <param name="right">The other value.</param>
    /// <returns>True when equal: exactly for a text, otherwise without regard to case and a trailing dot.</returns>
    private static bool SameValue(RegistrarDnsRecordType type, string left, string right)
    {
        return type == RegistrarDnsRecordType.Txt
            ? string.Equals(Unquote(left.Trim()), Unquote(right.Trim()), StringComparison.Ordinal)
            : string.Equals(left.Trim().TrimEnd('.'), right.Trim().TrimEnd('.'), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Builds the record of a read line.</summary>
    /// <param name="type">The type.</param>
    /// <param name="host">The relative host.</param>
    /// <param name="rdata">The tokens after the type.</param>
    /// <param name="ttl">The TTL, zero when the line had none.</param>
    /// <returns>The record, or null when the record data does not fit the type.</returns>
    private static RegistrarDnsRecord? Build(RegistrarDnsRecordType type, string host, string[] rdata, int ttl)
    {
        if (type is RegistrarDnsRecordType.Mx or RegistrarDnsRecordType.Srv)
        {
            var hasPriority = int.TryParse(rdata[0], NumberStyles.None, CultureInfo.InvariantCulture, out var priority);
            return hasPriority && rdata.Length >= 2
                ? new RegistrarDnsRecord(null, type, host, string.Join(' ', rdata[1..]), ttl, priority)
                : null;
        }

        var value = string.Join(' ', rdata);
        return new RegistrarDnsRecord(
            null,
            type,
            host,
            type == RegistrarDnsRecordType.Txt ? Unquote(value) : value,
            ttl,
            null);
    }

    /// <summary>Makes an owner name relative to the zone.</summary>
    /// <param name="owner">The owner name as written.</param>
    /// <param name="zone">The zone.</param>
    /// <returns><c>@</c> for the apex, otherwise the labels in front of the zone, or the name as written.</returns>
    private static string HostOf(string owner, string zone)
    {
        if (!owner.EndsWith('.'))
        {
            return owner;
        }

        var absolute = owner.TrimEnd('.').ToLowerInvariant();
        if (absolute == zone)
        {
            return Apex;
        }

        var suffix = "." + zone;
        return absolute.EndsWith(suffix, StringComparison.Ordinal) ? absolute[..^suffix.Length] : owner;
    }

    /// <summary>Puts a text value in quotes, escaping inner quotes, unless it is quoted already.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The quoted value.</returns>
    private static string QuoteText(string value)
    {
        return value.Length >= 2 && value[0] == Quote && value[^1] == Quote
            ? value
            : Quote + value.Replace("\"", "\\\"", StringComparison.Ordinal) + Quote;
    }

    /// <summary>Removes the quotes around one quoted text.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text without the outer quotes and with inner quotes unescaped, or the value as it was.</returns>
    private static string Unquote(string value)
    {
        return value.Length >= 2 && value[0] == Quote && value[^1] == Quote
            ? value[1..^1].Replace("\\\"", "\"", StringComparison.Ordinal)
            : value;
    }

    /// <summary>Gets the word of a record type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The word, or null for an undefined value.</returns>
    private static string? WordOf(RegistrarDnsRecordType type)
    {
        return Types.FirstOrDefault(pair => pair.Value == type).Key;
    }
}
