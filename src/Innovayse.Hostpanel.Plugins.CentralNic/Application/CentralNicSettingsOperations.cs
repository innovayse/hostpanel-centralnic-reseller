using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.CentralNic.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// The operations that read or change the settings of a domain: nameservers, transfer lock, renewal mode, the
/// authorization code, the outgoing transfer and the contacts. Each reads the domain first and answers a domain already
/// in the wanted state as applied, without sending a change.
/// </summary>
internal sealed class CentralNicSettingsOperations
{
    /// <summary>The commands the plugin sends.</summary>
    private readonly ICentralNicApi _api;

    /// <summary>Reads a domain before an operation on it.</summary>
    private readonly CentralNicDomainLoader _loader;

    /// <summary>Creates the contact handles of a contact change.</summary>
    private readonly CentralNicContactHandles _contacts;

    /// <summary>Initializes a new instance of the <see cref="CentralNicSettingsOperations"/> class.</summary>
    /// <param name="api">The commands the plugin sends.</param>
    /// <param name="loader">Reads a domain before an operation on it.</param>
    /// <param name="contacts">Creates the contact handles of a contact change.</param>
    public CentralNicSettingsOperations(
        ICentralNicApi api,
        CentralNicDomainLoader loader,
        CentralNicContactHandles contacts)
    {
        _api = api;
        _loader = loader;
        _contacts = contacts;
    }

    /// <summary>Unlocks the domain and makes sure an authorization code is set.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied when it was already prepared, not found, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.NotRead(loaded.Failure);
        }

        var locked = domain.Info.TransferLocked == true;
        var hasCode = domain.Info.AuthCode is not null;
        if (!locked && hasCode)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        if (locked)
        {
            var unlocked = await _api.SetTransferLockAsync(domain.Connection, domain.Domain, false, ct);
            if (unlocked.Failure is { } failure)
            {
                return CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.TransferNotAllowed);
            }
        }

        if (!hasCode)
        {
            var code = await _api.SetAuthCodeAsync(domain.Connection, domain.Domain, ct);
            if (code.Failure is { } failure)
            {
                return CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.TransferNotAllowed);
            }
        }

        return OperationResult<RegistrarRefusalReason>.Done();
    }

    /// <summary>Reads the authorization code, setting one when the domain has none.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The code, not found, or a refusal.</returns>
    public async Task<ValueResult<RegistrarEppCode, RegistrarRefusalReason>> GetEppCodeAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.ValueFailure<RegistrarEppCode>(
                loaded.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
        }

        if (domain.Info.AuthCode is { } existing)
        {
            return ValueResult<RegistrarEppCode, RegistrarRefusalReason>.Done(new RegistrarEppCode(existing));
        }

        var set = await _api.SetAuthCodeAsync(domain.Connection, domain.Domain, ct);
        return set.Value is { } code
            ? ValueResult<RegistrarEppCode, RegistrarRefusalReason>.Done(new RegistrarEppCode(code))
            : CentralNicOutcomes.ValueFailure<RegistrarEppCode>(
                set.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
    }

    /// <summary>Replaces the nameservers; the same set in any order is applied already.</summary>
    /// <param name="context">The account, the domain and the nameservers.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        var nameservers = CentralNicNameservers.Normalize(context.Nameservers);
        if (nameservers is null || nameservers.Count < CentralNicLimits.MinNameservers)
        {
            return CentralNicOutcomes.Rejected(RegistrarRefusalReason.NameserverInvalid);
        }

        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.NotRead(loaded.Failure);
        }

        if (CentralNicNameservers.SameSet(domain.Info.Nameservers, nameservers))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var changed = await _api.SetNameserversAsync(domain.Connection, domain.Domain, nameservers, ct);
        return changed.Failure is { } failure
            ? CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.NameserverInvalid)
            : OperationResult<RegistrarRefusalReason>.Done();
    }

    /// <summary>Sets the renewal mode to AUTORENEW or AUTOEXPIRE.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.NotRead(loaded.Failure);
        }

        var mode = CentralNicRenewalModes.For(context.Enabled);
        if (string.Equals(domain.Info.RenewalMode, mode, StringComparison.Ordinal))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var changed = await _api.SetRenewalModeAsync(domain.Connection, domain.Domain, mode, ct);
        return changed.Failure is { } failure
            ? CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other)
            : OperationResult<RegistrarRefusalReason>.Done();
    }

    /// <summary>Sets the transfer lock.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.NotRead(loaded.Failure);
        }

        if (domain.Info.TransferLocked == context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var changed = await _api.SetTransferLockAsync(domain.Connection, domain.Domain, context.Enabled, ct);
        return changed.Failure is { } failure
            ? CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other)
            : OperationResult<RegistrarRefusalReason>.Done();
    }

    /// <summary>Reads the registrant of the domain.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The registrant, not found, or a refusal.</returns>
    public async Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.ValueFailure<RegistrarContact>(
                loaded.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
        }

        if (domain.Info.OwnerContact is not { } handle)
        {
            return ValueResult<RegistrarContact, RegistrarRefusalReason>.Refused(RegistrarRefusalReason.Other);
        }

        var contact = await _api.StatusContactAsync(domain.Connection, handle, ct);
        return contact.Value is { } value
            ? ValueResult<RegistrarContact, RegistrarRefusalReason>.Done(value)
            : CentralNicOutcomes.Refused<RegistrarContact>(
                contact.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.Other);
    }

    /// <summary>
    /// Sets the contacts of the domain: new handles for the registrant and the roles, then ModifyDomain. A registrant
    /// that already holds the same details is applied already.
    /// </summary>
    /// <param name="context">The account, the domain and the contacts.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(context.Connection, context.Domain.Name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicOutcomes.NotRead(loaded.Failure);
        }

        if (domain.Info.OwnerContact is { } handle)
        {
            var current = await _api.StatusContactAsync(domain.Connection, handle, ct);
            if (current.Value is { } held && CentralNicContacts.SameDetails(held, context.Contact))
            {
                return OperationResult<RegistrarRefusalReason>.AlreadyDone();
            }
        }

        var handles = await _contacts.CreateAsync(domain.Connection, context.Contact, context.RoleContacts, ct);
        if (handles.Value is not { } contacts)
        {
            return CentralNicOutcomes.ActionFailure(
                handles.Failure ?? CentralNicFailure.Other,
                RegistrarRefusalReason.ContactInvalid);
        }

        var changed = await _api.SetContactsAsync(domain.Connection, domain.Domain, contacts, ct);
        return changed.Failure is { } failure
            ? CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.ContactInvalid)
            : OperationResult<RegistrarRefusalReason>.Done();
    }
}
