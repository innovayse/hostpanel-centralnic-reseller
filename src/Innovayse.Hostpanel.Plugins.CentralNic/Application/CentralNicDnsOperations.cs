using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.CentralNic.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// The DNS records of a domain in the vendor's KeyDNS zone, and the switch that creates or deletes that zone. Every
/// change reads the zone first: a record already there is not added twice and a record already gone is not removed
/// twice. Records are found by type, host, value and priority, because the API keeps no record id; a removal sends
/// back the exact line the API wrote.
/// </summary>
/// <remarks>
/// The records only answer DNS queries while the domain is delegated to the vendor's nameservers; the switch does not
/// change the nameservers, which stay under the host's nameserver operation.
/// </remarks>
internal sealed class CentralNicDnsOperations
{
    /// <summary>The commands the plugin sends.</summary>
    private readonly ICentralNicApi _api;

    /// <summary>Reads a domain before an operation on it.</summary>
    private readonly CentralNicDomainLoader _loader;

    /// <summary>Initializes a new instance of the <see cref="CentralNicDnsOperations"/> class.</summary>
    /// <param name="api">The commands the plugin sends.</param>
    /// <param name="loader">Reads a domain before an operation on it.</param>
    public CentralNicDnsOperations(ICentralNicApi api, CentralNicDomainLoader loader)
    {
        _api = api;
        _loader = loader;
    }

    /// <summary>Reads the records; a domain without a zone has none.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records, not found, or a refusal.</returns>
    public async Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.ValueFailure<IReadOnlyList<RegistrarDnsRecord>>(
                loaded.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
        }

        var zone = await ReadZoneAsync(domain, ct);
        if (zone.Value is not { } records)
        {
            return CentralNicOutcomes.Refused<IReadOnlyList<RegistrarDnsRecord>>(
                zone.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
        }

        IReadOnlyList<RegistrarDnsRecord> list = records.Select(record => record.Record).ToList();
        return ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>.Done(list);
    }

    /// <summary>Adds a record, creating the zone when the domain has none.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        var line = CentralNicDnsRecords.Format(context.Record);
        if (line is null)
        {
            return CentralNicOutcomes.Rejected(RegistrarRefusalReason.DnsRecordInvalid);
        }

        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.NotRead(loaded.Failure);
        }

        var zone = await _api.QueryDnsRecordsAsync(domain.Connection, domain.Domain, ct);
        if (zone.Failure == CentralNicFailure.NotFound)
        {
            return Answer(await _api.AddDnsZoneAsync(domain.Connection, domain.Domain, [line], ct));
        }

        if (zone.Value is not { } records)
        {
            return CentralNicOutcomes.NotRead(zone.Failure);
        }

        if (records.Any(record => CentralNicDnsRecords.SameRecord(record.Record, context.Record)))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return Answer(await _api.ModifyDnsZoneAsync(domain.Connection, domain.Domain, [line], [], ct));
    }

    /// <summary>
    /// Replaces a record in one ModifyDNSZone command. A zone that already holds the new record and not the old one is
    /// applied already; one that holds neither has no such record.
    /// </summary>
    /// <param name="context">The account, the domain, the current and the new record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        var line = CentralNicDnsRecords.Format(context.Updated);
        if (line is null)
        {
            return CentralNicOutcomes.Rejected(RegistrarRefusalReason.DnsRecordInvalid);
        }

        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.NotRead(loaded.Failure);
        }

        var zone = await ReadZoneAsync(domain, ct);
        if (zone.Value is not { } records)
        {
            return CentralNicOutcomes.NotRead(zone.Failure);
        }

        var current = records.FirstOrDefault(record => CentralNicDnsRecords.SameRecord(record.Record, context.Current));
        var updatedThere = records.Any(record => CentralNicDnsRecords.SameRecordAndTtl(record.Record, context.Updated));
        if (current is null)
        {
            return updatedThere
                ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
                : OperationResult<RegistrarRefusalReason>.NotFound();
        }

        if (CentralNicDnsRecords.SameRecordAndTtl(current.Record, context.Updated))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return Answer(await _api.ModifyDnsZoneAsync(domain.Connection, domain.Domain, [line], [current.Line], ct));
    }

    /// <summary>Removes a record; one that is already gone is applied.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found for an unknown domain, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.NotRead(loaded.Failure);
        }

        var zone = await ReadZoneAsync(domain, ct);
        if (zone.Value is not { } records)
        {
            return CentralNicOutcomes.NotRead(zone.Failure);
        }

        var found = records.FirstOrDefault(record => CentralNicDnsRecords.SameRecord(record.Record, context.Record));
        if (found is null)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return Answer(await _api.ModifyDnsZoneAsync(domain.Connection, domain.Domain, [], [found.Line], ct));
    }

    /// <summary>
    /// Switches DNS hosting of the domain on (creates an empty zone) or off (deletes the zone and every record in it).
    /// </summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetDnsManagementAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.NotRead(loaded.Failure);
        }

        var status = await _api.StatusDnsZoneAsync(domain.Connection, domain.Domain, ct);
        if (status.Failure is { } failure && failure != CentralNicFailure.NotFound)
        {
            return CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        var exists = status.Succeeded;
        if (exists == context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var changed = context.Enabled
            ? await _api.AddDnsZoneAsync(domain.Connection, domain.Domain, [], ct)
            : await _api.DeleteDnsZoneAsync(domain.Connection, domain.Domain, ct);
        return changed.Failure switch
        {
            null => OperationResult<RegistrarRefusalReason>.Done(),
            CentralNicFailure.Duplicate or CentralNicFailure.NotFound =>
                OperationResult<RegistrarRefusalReason>.AlreadyDone(),
            { } refused => CentralNicOutcomes.ActionFailure(refused, RegistrarRefusalReason.Other),
        };
    }

    /// <summary>Reads the records of the zone; a domain without a zone has none.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records, or the refusal of the list.</returns>
    private async Task<CentralNicResult<IReadOnlyList<CentralNicZoneRecord>>> ReadZoneAsync(
        CentralNicLoaded domain,
        CancellationToken ct)
    {
        var zone = await _api.QueryDnsRecordsAsync(domain.Connection, domain.Domain, ct);
        return zone.Failure == CentralNicFailure.NotFound
            ? CentralNicResult<IReadOnlyList<CentralNicZoneRecord>>.Of([])
            : zone;
    }

    /// <summary>Answers a zone change.</summary>
    /// <param name="result">What the API answered.</param>
    /// <returns>Done, or the refusal as an invalid record.</returns>
    private static OperationResult<RegistrarRefusalReason> Answer(CentralNicResult result)
    {
        return result.Failure is { } failure
            ? CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.DnsRecordInvalid)
            : OperationResult<RegistrarRefusalReason>.Done();
    }
}
