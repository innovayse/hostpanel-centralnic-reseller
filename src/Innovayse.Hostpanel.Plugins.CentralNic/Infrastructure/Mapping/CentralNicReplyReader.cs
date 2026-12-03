using System.Globalization;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Mapping;

/// <summary>Reads the Domain values out of the replies of the read commands.</summary>
internal static class CentralNicReplyReader
{
    /// <summary>The separator of the destinations of a mail forwarding.</summary>
    private const char ListSeparator = ',';

    /// <summary>Reads a StatusDomain reply.</summary>
    /// <param name="domain">The normalized name that was asked for.</param>
    /// <param name="reply">The reply.</param>
    /// <returns>The domain.</returns>
    public static CentralNicDomainInfo Domain(string domain, CentralNicReply reply)
    {
        var statuses = reply.All(CentralNicProperties.Status)
            .Select(status => status.Trim())
            .Where(status => status.Length > 0)
            .ToList();
        var nameservers = reply.All(CentralNicProperties.Nameserver)
            .Select(host => host.Trim().TrimEnd('.').ToLowerInvariant())
            .Where(host => host.Length > 0)
            .ToList();
        var transferLock = reply.First(CentralNicProperties.TransferLock);
        return new CentralNicDomainInfo(
            domain,
            statuses,
            CentralNicDates.Parse(reply.First(CentralNicProperties.CreatedDate)),
            CentralNicDates.Parse(reply.First(CentralNicProperties.ExpirationDate)),
            transferLock switch
            {
                CentralNicParameters.On => true,
                CentralNicParameters.Off => false,
                _ => null,
            },
            reply.First(CentralNicProperties.RenewalMode),
            reply.First(CentralNicProperties.Auth),
            nameservers,
            reply.First(CentralNicProperties.OwnerContact));
    }

    /// <summary>Reads a CheckDomain reply whose code is 210 or 211.</summary>
    /// <param name="reply">The reply.</param>
    /// <returns>The availability, with the premium fee when the fee class is premium.</returns>
    public static CentralNicAvailability Availability(CentralNicReply reply)
    {
        var available = reply.Code == CentralNicReturnCodes.DomainAvailable;
        var premium = string.Equals(
            reply.First(CentralNicProperties.FeeClass),
            CentralNicProperties.PremiumClass,
            StringComparison.OrdinalIgnoreCase);
        var currency = reply.First(CentralNicProperties.FeeCurrency);
        var amount = CentralNicMoney.Parse(reply.First(CentralNicProperties.FeeAmount));
        return premium && amount is not null && CentralNicMoney.IsCurrency(currency)
            ? new CentralNicAvailability(available, amount, currency)
            : new CentralNicAvailability(available, null, null);
    }

    /// <summary>Reads the total of a QueryDomainList reply.</summary>
    /// <param name="reply">The reply.</param>
    /// <returns>The count; its total is null when missing or not a number.</returns>
    public static CentralNicDomainCount Count(CentralNicReply reply)
    {
        var total = int.TryParse(
            reply.First(CentralNicProperties.Total),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var read);
        return new CentralNicDomainCount(total ? read : null);
    }

    /// <summary>Reads the rows of a QueryZoneList reply.</summary>
    /// <param name="reply">The reply.</param>
    /// <returns>The rows that are active and carry a zone, a currency and the three fees; others are skipped.</returns>
    public static IReadOnlyList<CentralNicZonePrice> ZonePrices(CentralNicReply reply)
    {
        var rows = new List<CentralNicZonePrice>();
        var zones = reply.All(CentralNicProperties.Zone);
        for (var index = 0; index < zones.Count; index++)
        {
            var zone = CentralNicDomainName.Normalize("x." + zones[index].Trim());
            var currency = reply.At(CentralNicProperties.Currency, index);
            var setup = CentralNicMoney.Parse(reply.At(CentralNicProperties.Setup, index));
            var annual = CentralNicMoney.Parse(reply.At(CentralNicProperties.Annual, index));
            var transfer = CentralNicMoney.Parse(reply.At(CentralNicProperties.Transfer, index));
            var active = reply.At(CentralNicProperties.Active, index) == CentralNicParameters.On;
            if (active
                && zone is not null
                && CentralNicMoney.IsCurrency(currency)
                && setup is not null
                && annual is not null
                && transfer is not null)
            {
                rows.Add(new CentralNicZonePrice(
                    CentralNicDomainName.ZoneOf(zone),
                    currency ?? string.Empty,
                    setup.Value,
                    annual.Value,
                    transfer.Value));
            }
        }

        return rows;
    }

    /// <summary>Reads the records of a QueryDNSZoneRRList reply.</summary>
    /// <param name="zone">The zone name.</param>
    /// <param name="reply">The reply.</param>
    /// <returns>The records of the types the host manages.</returns>
    public static IReadOnlyList<CentralNicZoneRecord> Records(string zone, CentralNicReply reply)
    {
        return reply.All(CentralNicProperties.ResourceRecord)
            .Select(line => CentralNicDnsRecords.Parse(line, zone))
            .OfType<CentralNicZoneRecord>()
            .ToList();
    }

    /// <summary>Reads the forwardings of a QueryMailFwdList reply asked with <c>WIDE=1</c>.</summary>
    /// <param name="reply">The reply.</param>
    /// <returns>The forwardings that carry a source and at least one destination.</returns>
    public static IReadOnlyList<CentralNicMailForward> MailForwards(CentralNicReply reply)
    {
        var forwards = new List<CentralNicMailForward>();
        var sources = reply.All(CentralNicProperties.From);
        for (var index = 0; index < sources.Count; index++)
        {
            var destinations = (reply.At(CentralNicProperties.To, index) ?? string.Empty)
                .Split(ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var source = sources[index].Trim();
            if (source.Length > 0 && destinations.Length > 0)
            {
                forwards.Add(new CentralNicMailForward(source, destinations));
            }
        }

        return forwards;
    }
}
