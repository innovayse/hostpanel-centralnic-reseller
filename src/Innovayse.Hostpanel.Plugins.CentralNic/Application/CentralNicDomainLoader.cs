using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// Reads a domain before an operation on it, so every change can tell a repeat from new work and an unknown domain is
/// answered as not found.
/// </summary>
internal sealed class CentralNicDomainLoader
{
    /// <summary>The commands the plugin sends.</summary>
    private readonly ICentralNicApi _api;

    /// <summary>Initializes a new instance of the <see cref="CentralNicDomainLoader"/> class.</summary>
    /// <param name="api">The commands the plugin sends.</param>
    public CentralNicDomainLoader(ICentralNicApi api)
    {
        _api = api;
    }

    /// <summary>Checks the account and the name, then reads the domain.</summary>
    /// <param name="connection">The account as the host hands it over.</param>
    /// <param name="name">The domain name as the host passed it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The domain, <see cref="CentralNicFailure.AccessDenied"/> for an account that is not configured,
    /// <see cref="CentralNicFailure.NotFound"/> for a name that is not valid or a domain the account does not hold, or
    /// the refusal of StatusDomain.
    /// </returns>
    public async Task<CentralNicResult<CentralNicLoaded>> LoadAsync(
        RegistrarConnection connection,
        string name,
        CancellationToken ct)
    {
        var checkedConnection = CentralNicConnection.TryCreate(connection);
        if (checkedConnection is null)
        {
            return CentralNicResult<CentralNicLoaded>.Refused(CentralNicFailure.AccessDenied);
        }

        var domain = CentralNicDomainName.Normalize(name);
        if (domain is null)
        {
            return CentralNicResult<CentralNicLoaded>.Refused(CentralNicFailure.NotFound);
        }

        var status = await _api.StatusDomainAsync(checkedConnection, domain, ct);
        return status.Value is { } info
            ? CentralNicResult<CentralNicLoaded>.Of(new CentralNicLoaded(checkedConnection, info))
            : CentralNicResult<CentralNicLoaded>.Refused(status.Failure ?? CentralNicFailure.Other);
    }
}
