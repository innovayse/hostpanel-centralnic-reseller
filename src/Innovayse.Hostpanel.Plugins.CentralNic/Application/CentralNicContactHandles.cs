using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// Creates the contact handles of the four roles of a domain. A domain refers to contacts by handle, so every
/// registration, transfer and contact change creates them first; a role without its own contact uses the registrant's
/// handle.
/// </summary>
internal sealed class CentralNicContactHandles
{
    /// <summary>The commands the plugin sends.</summary>
    private readonly ICentralNicApi _api;

    /// <summary>Initializes a new instance of the <see cref="CentralNicContactHandles"/> class.</summary>
    /// <param name="api">The commands the plugin sends.</param>
    public CentralNicContactHandles(ICentralNicApi api)
    {
        _api = api;
    }

    /// <summary>Creates the handles.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="registrant">The registrant. Personal data.</param>
    /// <param name="roles">The contacts of the other roles; a missing one is the registrant.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The handles, or the first refusal of AddContact.</returns>
    public async Task<CentralNicResult<CentralNicRoleHandles>> CreateAsync(
        CentralNicConnection connection,
        RegistrarContact registrant,
        RegistrarRoleContacts roles,
        CancellationToken ct)
    {
        var owner = await _api.AddContactAsync(connection, registrant, ct);
        if (owner.Value is not { } ownerHandle)
        {
            return Failed(owner);
        }

        var admin = await HandleOfAsync(connection, roles.Admin, ownerHandle, ct);
        if (admin.Value is not { } adminHandle)
        {
            return Failed(admin);
        }

        var tech = await HandleOfAsync(connection, roles.Technical, ownerHandle, ct);
        if (tech.Value is not { } techHandle)
        {
            return Failed(tech);
        }

        var billing = await HandleOfAsync(connection, roles.Billing, ownerHandle, ct);
        if (billing.Value is not { } billingHandle)
        {
            return Failed(billing);
        }

        return CentralNicResult<CentralNicRoleHandles>.Of(
            new CentralNicRoleHandles(ownerHandle, adminHandle, techHandle, billingHandle));
    }

    /// <summary>Creates the handle of one role, or reuses the registrant's when the role has no contact.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="contact">The contact of the role, or null.</param>
    /// <param name="ownerHandle">The registrant's handle.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The handle, or the refusal.</returns>
    private async Task<CentralNicResult<string>> HandleOfAsync(
        CentralNicConnection connection,
        RegistrarContact? contact,
        string ownerHandle,
        CancellationToken ct)
    {
        return contact is null
            ? CentralNicResult<string>.Of(ownerHandle)
            : await _api.AddContactAsync(connection, contact, ct);
    }

    /// <summary>Carries a refusal of AddContact over to the result of the handles.</summary>
    /// <param name="result">The refused result.</param>
    /// <returns>The refusal.</returns>
    private static CentralNicResult<CentralNicRoleHandles> Failed(CentralNicResult<string> result)
    {
        return CentralNicResult<CentralNicRoleHandles>.Refused(
            result.Failure ?? CentralNicFailure.Other);
    }
}
