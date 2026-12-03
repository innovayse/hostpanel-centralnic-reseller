using System.Globalization;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;
using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Mapping;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure;

/// <summary>
/// The CentralNic Reseller HTTP API behind <see cref="ICentralNicApi"/>: builds each documented command, sends it
/// through <see cref="CentralNicHttp"/> and reads the reply into Domain values. A refusal is logged with the command
/// and the return code only; never a parameter, a property or the description.
/// </summary>
internal sealed class CentralNicApiClient : ICentralNicApi
{
    /// <summary>The bounded HTTP layer.</summary>
    private readonly CentralNicHttp _http;

    /// <summary>The logger a refusal is written to, with the command and the code only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="CentralNicApiClient"/> class.</summary>
    /// <param name="http">The bounded HTTP layer.</param>
    /// <param name="logger">The logger.</param>
    public CentralNicApiClient(CentralNicHttp http, ILogger logger)
    {
        _http = http;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<CentralNicResult<CentralNicAvailability>> CheckDomainAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct)
    {
        var reply = await SendAsync(
            connection,
            CentralNicCommands.CheckDomain,
            [Pair(CentralNicParameters.Domain, domain)],
            ct);
        if (reply.Code is CentralNicReturnCodes.DomainAvailable or CentralNicReturnCodes.DomainNotAvailable)
        {
            return CentralNicResult<CentralNicAvailability>.Of(CentralNicReplyReader.Availability(reply));
        }

        return CentralNicResult<CentralNicAvailability>.Refused(FailureOf(reply, CentralNicCommands.CheckDomain));
    }

    /// <inheritdoc/>
    public async Task<CentralNicResult<CentralNicDomainInfo>> StatusDomainAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct)
    {
        var reply = await SendAsync(
            connection,
            CentralNicCommands.StatusDomain,
            [Pair(CentralNicParameters.Domain, domain)],
            ct);
        return reply.Code == CentralNicReturnCodes.Success
            ? CentralNicResult<CentralNicDomainInfo>.Of(CentralNicReplyReader.Domain(domain, reply))
            : CentralNicResult<CentralNicDomainInfo>.Refused(FailureOf(
                reply,
                CentralNicCommands.StatusDomain,
                logRefusal: CentralNicFailures.Of(reply.Code) is not CentralNicFailure.NotFound));
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> StatusDomainTransferAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            CentralNicCommands.StatusDomainTransfer,
            [Pair(CentralNicParameters.Domain, domain)],
            ct);
    }

    /// <inheritdoc/>
    public async Task<CentralNicResult<string>> AddContactAsync(
        CentralNicConnection connection,
        RegistrarContact contact,
        CancellationToken ct)
    {
        var reply = await SendAsync(
            connection,
            CentralNicCommands.AddContact,
            CentralNicContactMapper.ToParameters(contact),
            ct);
        if (reply.Code != CentralNicReturnCodes.Success)
        {
            return CentralNicResult<string>.Refused(FailureOf(reply, CentralNicCommands.AddContact));
        }

        var handle = reply.First(CentralNicProperties.Contact)
            ?? throw new CentralNicUnexpectedReplyException(CentralNicCommands.AddContact, "no contact handle");
        return CentralNicResult<string>.Of(handle);
    }

    /// <inheritdoc/>
    public async Task<CentralNicResult<RegistrarContact>> StatusContactAsync(
        CentralNicConnection connection,
        string handle,
        CancellationToken ct)
    {
        var reply = await SendAsync(
            connection,
            CentralNicCommands.StatusContact,
            [Pair(CentralNicParameters.Contact, handle)],
            ct);
        if (reply.Code != CentralNicReturnCodes.Success)
        {
            return CentralNicResult<RegistrarContact>.Refused(FailureOf(reply, CentralNicCommands.StatusContact));
        }

        var contact = CentralNicContactMapper.FromReply(reply)
            ?? throw new CentralNicUnexpectedReplyException(
                CentralNicCommands.StatusContact,
                "a contact field is missing");
        return CentralNicResult<RegistrarContact>.Of(contact);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> AddDomainAsync(
        CentralNicConnection connection,
        CentralNicRegistration registration,
        CancellationToken ct)
    {
        var parameters = new List<KeyValuePair<string, string>>
        {
            Pair(CentralNicParameters.Domain, registration.Domain),
            Pair(CentralNicParameters.Period, Number(registration.Years)),
        };
        parameters.AddRange(Contacts(registration.Contacts));
        parameters.AddRange(Nameservers(registration.Nameservers));
        return ChangeAsync(connection, CentralNicCommands.AddDomain, parameters, ct);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> RequestTransferAsync(
        CentralNicConnection connection,
        CentralNicTransferOrder order,
        CancellationToken ct)
    {
        var parameters = new List<KeyValuePair<string, string>>
        {
            Pair(CentralNicParameters.Domain, order.Domain),
            Pair(CentralNicParameters.Action, CentralNicParameters.ActionRequest),
            Pair(CentralNicParameters.Auth, order.AuthCode),
            Pair(CentralNicParameters.Period, Number(order.Years)),
        };
        parameters.AddRange(Contacts(order.Contacts));
        return ChangeAsync(connection, CentralNicCommands.TransferDomain, parameters, ct);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> CancelTransferAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            CentralNicCommands.TransferDomain,
            [
                Pair(CentralNicParameters.Domain, domain),
                Pair(CentralNicParameters.Action, CentralNicParameters.ActionCancel),
            ],
            ct);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> RenewDomainAsync(
        CentralNicConnection connection,
        string domain,
        int years,
        int expirationYear,
        CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            CentralNicCommands.RenewDomain,
            [
                Pair(CentralNicParameters.Domain, domain),
                Pair(CentralNicParameters.Period, Number(years)),
                Pair(CentralNicParameters.Expiration, Number(expirationYear)),
            ],
            ct);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> SetNameserversAsync(
        CentralNicConnection connection,
        string domain,
        IReadOnlyList<string> nameservers,
        CancellationToken ct)
    {
        var parameters = new List<KeyValuePair<string, string>> { Pair(CentralNicParameters.Domain, domain) };
        parameters.AddRange(Nameservers(nameservers));
        return ChangeAsync(connection, CentralNicCommands.ModifyDomain, parameters, ct);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> SetTransferLockAsync(
        CentralNicConnection connection,
        string domain,
        bool locked,
        CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            CentralNicCommands.ModifyDomain,
            [
                Pair(CentralNicParameters.Domain, domain),
                Pair(CentralNicParameters.TransferLock, locked ? CentralNicParameters.On : CentralNicParameters.Off),
            ],
            ct);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> SetContactsAsync(
        CentralNicConnection connection,
        string domain,
        CentralNicRoleHandles contacts,
        CancellationToken ct)
    {
        var parameters = new List<KeyValuePair<string, string>> { Pair(CentralNicParameters.Domain, domain) };
        parameters.AddRange(Contacts(contacts));
        return ChangeAsync(connection, CentralNicCommands.ModifyDomain, parameters, ct);
    }

    /// <inheritdoc/>
    public async Task<CentralNicResult<string>> SetAuthCodeAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct)
    {
        var reply = await SendAsync(
            connection,
            CentralNicCommands.SetAuthCode,
            [
                Pair(CentralNicParameters.Domain, domain),
                Pair(CentralNicParameters.Action, CentralNicParameters.ActionSet),
            ],
            ct);
        if (reply.Code != CentralNicReturnCodes.Success)
        {
            return CentralNicResult<string>.Refused(FailureOf(reply, CentralNicCommands.SetAuthCode));
        }

        var code = reply.First(CentralNicProperties.Auth)
            ?? throw new CentralNicUnexpectedReplyException(CentralNicCommands.SetAuthCode, "no authorization code");
        return CentralNicResult<string>.Of(code);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> SetRenewalModeAsync(
        CentralNicConnection connection,
        string domain,
        string mode,
        CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            CentralNicCommands.SetDomainRenewalMode,
            [Pair(CentralNicParameters.Domain, domain), Pair(CentralNicParameters.RenewalMode, mode)],
            ct);
    }

    /// <inheritdoc/>
    public async Task<CentralNicResult<CentralNicDomainCount>> CountDomainsAsync(
        CentralNicConnection connection,
        CancellationToken ct)
    {
        var reply = await SendAsync(
            connection,
            CentralNicCommands.QueryDomainList,
            [Pair(CentralNicParameters.Limit, Number(CentralNicLimits.ConnectionProbeSize))],
            ct);
        return reply.Code == CentralNicReturnCodes.Success
            ? CentralNicResult<CentralNicDomainCount>.Of(CentralNicReplyReader.Count(reply))
            : CentralNicResult<CentralNicDomainCount>.Refused(FailureOf(reply, CentralNicCommands.QueryDomainList));
    }

    /// <inheritdoc/>
    public async Task<CentralNicResult<IReadOnlyList<CentralNicZonePrice>>> QueryZonePricesAsync(
        CentralNicConnection connection,
        CancellationToken ct)
    {
        var reply = await SendAsync(connection, CentralNicCommands.QueryZoneList, [], ct);
        return reply.Code == CentralNicReturnCodes.Success
            ? CentralNicResult<IReadOnlyList<CentralNicZonePrice>>.Of(CentralNicReplyReader.ZonePrices(reply))
            : CentralNicResult<IReadOnlyList<CentralNicZonePrice>>.Refused(
                FailureOf(reply, CentralNicCommands.QueryZoneList));
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> StatusDnsZoneAsync(CentralNicConnection connection, string zone, CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            CentralNicCommands.StatusDnsZone,
            [Pair(CentralNicParameters.DnsZone, zone)],
            ct);
    }

    /// <inheritdoc/>
    public async Task<CentralNicResult<IReadOnlyList<CentralNicZoneRecord>>> QueryDnsRecordsAsync(
        CentralNicConnection connection,
        string zone,
        CancellationToken ct)
    {
        var reply = await SendAsync(
            connection,
            CentralNicCommands.QueryDnsZoneRecordList,
            [Pair(CentralNicParameters.DnsZone, zone)],
            ct);
        return reply.Code == CentralNicReturnCodes.Success
            ? CentralNicResult<IReadOnlyList<CentralNicZoneRecord>>.Of(CentralNicReplyReader.Records(zone, reply))
            : CentralNicResult<IReadOnlyList<CentralNicZoneRecord>>.Refused(
                FailureOf(reply, CentralNicCommands.QueryDnsZoneRecordList));
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> AddDnsZoneAsync(
        CentralNicConnection connection,
        string zone,
        IReadOnlyList<string> lines,
        CancellationToken ct)
    {
        var parameters = new List<KeyValuePair<string, string>> { Pair(CentralNicParameters.DnsZone, zone) };
        parameters.AddRange(Numbered(CentralNicParameters.RecordPrefix, lines));
        return ChangeAsync(connection, CentralNicCommands.AddDnsZone, parameters, ct);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> ModifyDnsZoneAsync(
        CentralNicConnection connection,
        string zone,
        IReadOnlyList<string> add,
        IReadOnlyList<string> remove,
        CancellationToken ct)
    {
        var parameters = new List<KeyValuePair<string, string>> { Pair(CentralNicParameters.DnsZone, zone) };
        parameters.AddRange(Numbered(CentralNicParameters.DeleteRecordPrefix, remove));
        parameters.AddRange(Numbered(CentralNicParameters.AddRecordPrefix, add));
        return ChangeAsync(connection, CentralNicCommands.ModifyDnsZone, parameters, ct);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> DeleteDnsZoneAsync(CentralNicConnection connection, string zone, CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            CentralNicCommands.DeleteDnsZone,
            [Pair(CentralNicParameters.DnsZone, zone)],
            ct);
    }

    /// <inheritdoc/>
    public async Task<CentralNicResult<IReadOnlyList<CentralNicMailForward>>> QueryMailForwardsAsync(
        CentralNicConnection connection,
        string zone,
        CancellationToken ct)
    {
        var reply = await SendAsync(
            connection,
            CentralNicCommands.QueryMailForwardList,
            [Pair(CentralNicParameters.DnsZone, zone), Pair(CentralNicParameters.Wide, CentralNicParameters.On)],
            ct);
        return reply.Code == CentralNicReturnCodes.Success
            ? CentralNicResult<IReadOnlyList<CentralNicMailForward>>.Of(CentralNicReplyReader.MailForwards(reply))
            : CentralNicResult<IReadOnlyList<CentralNicMailForward>>.Refused(
                FailureOf(reply, CentralNicCommands.QueryMailForwardList));
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> AddMailForwardAsync(
        CentralNicConnection connection,
        string from,
        string to,
        CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            CentralNicCommands.AddMailForward,
            [Pair(CentralNicParameters.From, from), Pair(CentralNicParameters.To, to)],
            ct);
    }

    /// <inheritdoc/>
    public Task<CentralNicResult> DeleteMailForwardAsync(
        CentralNicConnection connection,
        string from,
        CancellationToken ct)
    {
        return ChangeAsync(
            connection,
            CentralNicCommands.DeleteMailForward,
            [Pair(CentralNicParameters.From, from)],
            ct);
    }

    /// <summary>Sends a command whose success is code 200 and that answers nothing the plugin reads.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="command">The command.</param>
    /// <param name="parameters">The parameters.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or the refusal.</returns>
    private async Task<CentralNicResult> ChangeAsync(
        CentralNicConnection connection,
        string command,
        IReadOnlyList<KeyValuePair<string, string>> parameters,
        CancellationToken ct)
    {
        var reply = await SendAsync(connection, command, parameters, ct);
        return reply.Code == CentralNicReturnCodes.Success
            ? CentralNicResult.Done
            : CentralNicResult.Refused(FailureOf(reply, command));
    }

    /// <summary>Sends a command through the HTTP layer.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="command">The command.</param>
    /// <param name="parameters">The parameters.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A reply with a success code or a documented refusal.</returns>
    private Task<CentralNicReply> SendAsync(
        CentralNicConnection connection,
        string command,
        IReadOnlyList<KeyValuePair<string, string>> parameters,
        CancellationToken ct)
    {
        return _http.SendAsync(connection, new CentralNicCall(command, parameters), ct);
    }

    /// <summary>
    /// Gets the failure of a reply that is not the success the command expects, and logs the command and the code.
    /// </summary>
    /// <param name="reply">The reply.</param>
    /// <param name="command">The command.</param>
    /// <param name="logRefusal">
    /// Whether to log the refusal; false for an answer the caller expects, such as a domain that is not in the account.
    /// </param>
    /// <returns>The failure.</returns>
    /// <exception cref="CentralNicUnexpectedReplyException">
    /// The code is a success other than the one the command answers, which the plugin does not understand.
    /// </exception>
    private CentralNicFailure FailureOf(CentralNicReply reply, string command, bool logRefusal = true)
    {
        var failure = CentralNicFailures.Of(reply.Code)
            ?? throw new CentralNicUnexpectedReplyException(command, $"return code {reply.Code} was not expected");
        if (logRefusal)
        {
            _logger.LogWarning(
                "CentralNic Reseller refused {Command} with return code {Code}.",
                command,
                reply.Code);
        }

        return failure;
    }

    /// <summary>Builds the parameters of the four contact roles.</summary>
    /// <param name="contacts">The handles.</param>
    /// <returns>The parameters.</returns>
    private static IEnumerable<KeyValuePair<string, string>> Contacts(CentralNicRoleHandles contacts)
    {
        yield return Pair(CentralNicParameters.OwnerContact, contacts.Owner);
        yield return Pair(CentralNicParameters.AdminContact, contacts.Admin);
        yield return Pair(CentralNicParameters.TechContact, contacts.Tech);
        yield return Pair(CentralNicParameters.BillingContact, contacts.Billing);
    }

    /// <summary>Builds the numbered nameserver parameters.</summary>
    /// <param name="nameservers">The nameservers.</param>
    /// <returns>The parameters <c>nameserver0</c> and on.</returns>
    private static IEnumerable<KeyValuePair<string, string>> Nameservers(IReadOnlyList<string> nameservers)
    {
        return Numbered(CentralNicParameters.NameserverPrefix, nameservers);
    }

    /// <summary>Builds numbered parameters from a prefix.</summary>
    /// <param name="prefix">The prefix.</param>
    /// <param name="values">The values.</param>
    /// <returns>The parameters <c>prefix0</c> and on.</returns>
    private static IEnumerable<KeyValuePair<string, string>> Numbered(string prefix, IReadOnlyList<string> values)
    {
        return values.Select((value, index) => Pair(prefix + Number(index), value));
    }

    /// <summary>Builds one parameter.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    /// <returns>The parameter.</returns>
    private static KeyValuePair<string, string> Pair(string name, string value)
    {
        return new KeyValuePair<string, string>(name, value);
    }

    /// <summary>Writes a number the way the API reads it.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The digits.</returns>
    private static string Number(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
