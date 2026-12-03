using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.CentralNic.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// The operations that sell a domain: availability, prices, registration, transfer in, renewal, the check on a
/// pending order and the cancellation of a transfer.
/// </summary>
/// <remarks>
/// CentralNic Reseller has no idempotency key for AddDomain, TransferDomain or RenewDomain (the <c>CLTRID</c> of some
/// commands is a trace id that "must be changed with every request"), and the host passes no order reference. So every
/// order reads the account first: a registration or a transfer that finds the domain held, or a transfer already
/// pending, answers <c>AlreadyApplied</c>, and a renewal is guarded by the expiry year the API checks itself. A retry
/// after a lost answer therefore never buys a domain twice. A transfer cancel is the one order the plugin remembers:
/// the API reads only pending transfers, so <see cref="CentralNicCancelledTransfers"/> keeps a marker of each cancel it
/// sends, and a repeat answers <c>AlreadyApplied</c>. When the API cannot be reached the call throws, so the host
/// keeps the order pending and never reports it as done.
/// </remarks>
internal sealed class CentralNicOrderOperations
{
    /// <summary>The commands the plugin sends.</summary>
    private readonly ICentralNicApi _api;

    /// <summary>Reads a domain before an operation on it.</summary>
    private readonly CentralNicDomainLoader _loader;

    /// <summary>Creates the contact handles of an order.</summary>
    private readonly CentralNicContactHandles _contacts;

    /// <summary>Remembers the transfers this plugin asked to cancel.</summary>
    private readonly CentralNicCancelledTransfers _cancelled;

    /// <summary>Initializes a new instance of the <see cref="CentralNicOrderOperations"/> class.</summary>
    /// <param name="api">The commands the plugin sends.</param>
    /// <param name="loader">Reads a domain before an operation on it.</param>
    /// <param name="contacts">Creates the contact handles of an order.</param>
    /// <param name="cancelled">Remembers the transfers this plugin asked to cancel.</param>
    public CentralNicOrderOperations(
        ICentralNicApi api,
        CentralNicDomainLoader loader,
        CentralNicContactHandles contacts,
        CentralNicCancelledTransfers cancelled)
    {
        _api = api;
        _loader = loader;
        _contacts = contacts;
        _cancelled = cancelled;
    }

    /// <summary>Checks whether a name can be registered.</summary>
    /// <param name="context">The account and the name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The availability, with the premium fee when the API states one, or a refusal.</returns>
    public async Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        var connection = CentralNicConnection.TryCreate(context.Connection);
        if (connection is null)
        {
            return ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.AccessDenied);
        }

        var domain = CentralNicDomainName.Normalize(context.DomainName);
        if (domain is null)
        {
            return ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Done(
                new RegistrarAvailability(false) { Reason = RegistrarAvailabilityReason.InvalidName });
        }

        var check = await _api.CheckDomainAsync(connection, domain, ct);
        if (check.Value is not { } availability)
        {
            return CentralNicOutcomes.Refused<RegistrarAvailability>(
                check.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
        }

        return ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Done(AvailabilityOf(availability));
    }

    /// <summary>Reads the one-year fees of the active zones of the account.</summary>
    /// <param name="context">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The price list, or a refusal.</returns>
    public async Task<ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>> GetTldPricingAsync(
        RegistrarPricingContext context,
        CancellationToken ct)
    {
        var connection = CentralNicConnection.TryCreate(context.Connection);
        if (connection is null)
        {
            return ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.AccessDenied);
        }

        var prices = await _api.QueryZonePricesAsync(connection, ct);
        if (prices.Value is not { } rows)
        {
            return CentralNicOutcomes.Refused<IReadOnlyList<RegistrarTldPricing>>(
                prices.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
        }

        IReadOnlyList<RegistrarTldPricing> list = rows.Select(row => row.ToPricing()).ToList();
        return ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>.Done(list);
    }

    /// <summary>
    /// Registers a domain. The account is read first; a domain it holds is the earlier attempt and is answered as
    /// applied. A registration refused as already registered is read again, so a lost answer is found as well.
    /// </summary>
    /// <param name="context">The registration.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, or a refusal.</returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
        CancellationToken ct)
    {
        var connection = CentralNicConnection.TryCreate(context.Connection);
        if (connection is null)
        {
            return Refused(RegistrarRefusalReason.AccessDenied);
        }

        var domain = CentralNicDomainName.Normalize(context.DomainName);
        if (domain is null)
        {
            return Refused(RegistrarRefusalReason.DomainUnavailable);
        }

        if (!IsPeriod(context.Years))
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var nameservers = CentralNicNameservers.Normalize(context.Nameservers);
        if (nameservers is null || nameservers.Count < CentralNicLimits.MinNameservers)
        {
            return Refused(RegistrarRefusalReason.NameserverInvalid);
        }

        var existing = await _api.StatusDomainAsync(connection, domain, ct);
        if (existing.Value is { } held)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(held));
        }

        if (existing.Failure != CentralNicFailure.NotFound)
        {
            return CentralNicOutcomes.Refused<RegistrarOrder>(
                existing.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
        }

        var handles = await _contacts.CreateAsync(connection, context.Contact, context.RoleContacts, ct);
        if (handles.Value is not { } contacts)
        {
            return CentralNicOutcomes.Refused<RegistrarOrder>(
                handles.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.ContactInvalid);
        }

        var added = await _api.AddDomainAsync(
            connection,
            new CentralNicRegistration(domain, context.Years, nameservers, contacts),
            ct);
        if (added.Failure is { } failure)
        {
            return await RegistrationRefusedAsync(connection, domain, failure, ct);
        }

        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(await OrderAfterAsync(connection, domain, ct));
    }

    /// <summary>
    /// Requests a transfer in. A domain the account already holds, or a transfer already pending, is the earlier
    /// attempt and is answered as applied.
    /// </summary>
    /// <param name="context">The transfer.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, which needs polling until the transfer completes, or a refusal.</returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        var connection = CentralNicConnection.TryCreate(context.Connection);
        if (connection is null)
        {
            return Refused(RegistrarRefusalReason.AccessDenied);
        }

        var domain = CentralNicDomainName.Normalize(context.DomainName);
        if (domain is null)
        {
            return Refused(RegistrarRefusalReason.TransferNotAllowed);
        }

        var authCode = context.EppCode.Trim();
        if (authCode.Length == 0 || authCode.Any(char.IsControl))
        {
            return Refused(RegistrarRefusalReason.EppCodeInvalid);
        }

        if (!IsPeriod(context.Years))
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var existing = await _api.StatusDomainAsync(connection, domain, ct);
        if (existing.Value is { } held)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(held));
        }

        if (existing.Failure != CentralNicFailure.NotFound)
        {
            return TransferRefused(existing.Failure ?? CentralNicFailure.Other);
        }

        var pending = await _api.StatusDomainTransferAsync(connection, domain, ct);
        if (pending.Succeeded)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(PendingOrder(domain));
        }

        if (pending.Failure != CentralNicFailure.NotFound)
        {
            return TransferRefused(pending.Failure ?? CentralNicFailure.Other);
        }

        var handles = await _contacts.CreateAsync(connection, context.Contact, context.RoleContacts, ct);
        if (handles.Value is not { } contacts)
        {
            return CentralNicOutcomes.Refused<RegistrarOrder>(
                handles.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.ContactInvalid);
        }

        var requested = await _api.RequestTransferAsync(
            connection,
            new CentralNicTransferOrder(domain, authCode, context.Years, contacts),
            ct);
        return requested.Failure switch
        {
            null => ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(PendingOrder(domain)),
            CentralNicFailure.TransferPending => ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(
                PendingOrder(domain)),
            { } failure => TransferRefused(failure),
        };
    }

    /// <summary>
    /// Renews a domain. The expiry the API holds is compared with the expiry the host held before the first attempt,
    /// and RenewDomain carries the current expiry year, which the API checks, so a repeat never renews twice.
    /// </summary>
    /// <param name="context">The renewal.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order with the new expiry, not found, or a refusal.</returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        if (!IsPeriod(context.Years))
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.ValueFailure<RegistrarOrder>(
                loaded.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
        }

        if (domain.Info.ExpiresAt is not { } expiresAt)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        if (context.CurrentExpiresAt is { } before && expiresAt.Year >= before.Year + context.Years)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(domain.Info));
        }

        var renewed = await _api.RenewDomainAsync(
            domain.Connection,
            domain.Domain,
            context.Years,
            expiresAt.Year,
            ct);
        if (renewed.Failure is CentralNicFailure.AlreadyRenewed)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(
                await OrderAfterAsync(domain.Connection, domain.Domain, ct));
        }

        if (renewed.Failure is { } failure)
        {
            return CentralNicOutcomes.ValueFailure<RegistrarOrder>(failure, RegistrarRefusalReason.Other);
        }

        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
            await OrderAfterAsync(domain.Connection, domain.Domain, ct));
    }

    /// <summary>Checks a pending order: the domain once held, or the transfer while it is pending.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, which needs polling while the domain is not active; not found when neither exists.</returns>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is { } domain)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(OrderOf(domain.Info));
        }

        var connection = CentralNicConnection.TryCreate(context.Connection);
        var name = CentralNicDomainName.Normalize(context.Domain.Name);
        if (loaded.Failure != CentralNicFailure.NotFound || connection is null || name is null)
        {
            return CentralNicOutcomes.ValueFailure<RegistrarOrder>(
                loaded.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
        }

        var pending = await _api.StatusDomainTransferAsync(connection, name, ct);
        return pending.Succeeded
            ? ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(PendingOrder(name))
            : CentralNicOutcomes.ValueFailure<RegistrarOrder>(
                pending.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
    }

    /// <summary>
    /// Cancels a pending transfer in. StatusDomainTransfer reports only a pending transfer, so the plugin records the
    /// cancel in its store before it sends it; a repeat that finds no pending transfer and that record answers applied.
    /// </summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done; applied when this plugin already cancelled the transfer; not found when no transfer is pending and none
    /// was cancelled here; or a refusal.
    /// </returns>
    public async Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var connection = CentralNicConnection.TryCreate(context.Connection);
        if (connection is null)
        {
            return CentralNicOutcomes.Rejected(RegistrarRefusalReason.AccessDenied);
        }

        var domain = CentralNicDomainName.Normalize(context.Domain.Name);
        if (domain is null)
        {
            return OperationResult<RegistrarRefusalReason>.NotFound();
        }

        var reference = context.Domain.RegistrarRef;
        var pending = await _api.StatusDomainTransferAsync(connection, domain, ct);
        if (pending.Failure == CentralNicFailure.NotFound)
        {
            return await _cancelled.WasRecordedAsync(connection, domain, reference, ct)
                ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
                : OperationResult<RegistrarRefusalReason>.NotFound();
        }

        if (pending.Failure is { } readFailure)
        {
            return CentralNicOutcomes.ActionFailure(readFailure, RegistrarRefusalReason.TransferNotAllowed);
        }

        // Recorded before the cancel is sent, so a cancel whose answer is lost is still answered applied on a repeat.
        await _cancelled.RecordAsync(connection, domain, reference, ct);
        var cancelled = await _api.CancelTransferAsync(connection, domain, ct);
        if (cancelled.Failure is not { } failure)
        {
            return OperationResult<RegistrarRefusalReason>.Done();
        }

        if (failure == CentralNicFailure.NotFound)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        await _cancelled.ForgetAsync(connection, domain, reference, ct);
        return CentralNicOutcomes.Rejected(TransferReason(failure));
    }

    /// <summary>Answers a registration that AddDomain refused.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="failure">The refusal.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Applied when the account holds the domain after all (an earlier attempt whose answer was lost), otherwise the
    /// refusal.
    /// </returns>
    private async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegistrationRefusedAsync(
        CentralNicConnection connection,
        string domain,
        CentralNicFailure failure,
        CancellationToken ct)
    {
        if (failure == CentralNicFailure.DomainUnavailable)
        {
            var again = await _api.StatusDomainAsync(connection, domain, ct);
            if (again.Value is { } held)
            {
                return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(OrderOf(held));
            }
        }

        return CentralNicOutcomes.Refused<RegistrarOrder>(failure, RegistrarRefusalReason.ContactInvalid);
    }

    /// <summary>Reads the domain after a change to answer its order.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order of the domain, or one that needs polling when the account does not show it yet.</returns>
    private async Task<RegistrarOrder> OrderAfterAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct)
    {
        var after = await _api.StatusDomainAsync(connection, domain, ct);
        return after.Value is { } info ? OrderOf(info) : PendingOrder(domain);
    }

    /// <summary>Builds the order of a domain the account holds.</summary>
    /// <param name="info">The domain.</param>
    /// <returns>The order: the domain name as the reference, its expiry, and polling while it is not active.</returns>
    private static RegistrarOrder OrderOf(CentralNicDomainInfo info)
    {
        return new RegistrarOrder(info.Name, info.ExpiresAt, !info.IsActive);
    }

    /// <summary>Builds the order of a domain that is not active yet.</summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The order, which needs polling.</returns>
    private static RegistrarOrder PendingOrder(string domain)
    {
        return new RegistrarOrder(domain, null, true);
    }

    /// <summary>Answers a transfer refusal.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<RegistrarOrder, RegistrarRefusalReason> TransferRefused(CentralNicFailure failure)
    {
        return Refused(TransferReason(failure));
    }

    /// <summary>
    /// Gets the reason of a transfer refusal: a refused value is the code, a state blocks the transfer.
    /// </summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The reason.</returns>
    private static RegistrarRefusalReason TransferReason(CentralNicFailure failure)
    {
        return failure is CentralNicFailure.StateConflict or CentralNicFailure.NotFound
            ? RegistrarRefusalReason.TransferNotAllowed
            : CentralNicOutcomes.ReasonOf(failure, RegistrarRefusalReason.EppCodeInvalid);
    }

    /// <summary>Builds a refusal of an order.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<RegistrarOrder, RegistrarRefusalReason> Refused(RegistrarRefusalReason reason)
    {
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Refused(reason);
    }

    /// <summary>Tells whether a period can be ordered.</summary>
    /// <param name="years">The years.</param>
    /// <returns>True for 1 to 10.</returns>
    private static bool IsPeriod(int years)
    {
        return years is >= CentralNicLimits.MinYears and <= CentralNicLimits.MaxYears;
    }

    /// <summary>Builds the availability the host reads.</summary>
    /// <param name="availability">What CheckDomain answered.</param>
    /// <returns>The availability, marked premium with its price when the API states a premium fee.</returns>
    private static RegistrarAvailability AvailabilityOf(CentralNicAvailability availability)
    {
        if (!availability.IsAvailable)
        {
            return new RegistrarAvailability(false) { Reason = RegistrarAvailabilityReason.Registered };
        }

        if (availability is { PremiumAmount: { } amount, PremiumCurrency: { } currency })
        {
            return new RegistrarAvailability(true)
            {
                Reason = RegistrarAvailabilityReason.Premium,
                PremiumPrice = new RegistrarPremiumPrice(currency, amount, null),
            };
        }

        return new RegistrarAvailability(true);
    }
}
