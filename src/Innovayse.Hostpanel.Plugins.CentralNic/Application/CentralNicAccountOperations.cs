using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// The connection test: a QueryDomainList of one row, which every login may send and which bills nothing.
/// </summary>
internal sealed class CentralNicAccountOperations
{
    /// <summary>The commands the plugin sends.</summary>
    private readonly ICentralNicApi _api;

    /// <summary>The logger an unreachable API is written to, with the kind and the code only.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="CentralNicAccountOperations"/> class.</summary>
    /// <param name="api">The commands the plugin sends.</param>
    /// <param name="logger">The logger.</param>
    public CentralNicAccountOperations(ICentralNicApi api, ILogger logger)
    {
        _api = api;
        _logger = logger;
    }

    /// <summary>Tests the saved login.</summary>
    /// <param name="context">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Connected with the number of domains, not configured for a missing or unusable login, authentication failed
    /// for a refused login, a refused permission or a caller address the account does not allow, or unreachable.
    /// </returns>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        var connection = CentralNicConnection.TryCreate(context.Connection);
        if (connection is null)
        {
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured);
        }

        try
        {
            var count = await _api.CountDomainsAsync(connection, ct);
            return count.Value is { } value
                ? PanelConnectionTestResult.Connected(null, value.Total)
                : PanelConnectionTestResult.Failed(OutcomeOf(count.Failure ?? CentralNicFailure.Other));
        }
        catch (CentralNicUnavailableException exception)
        {
            _logger.LogWarning(
                "The CentralNic Reseller connection test got no answer ({Kind}, code {Code}).",
                exception.Kind,
                exception.Code);
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }

    /// <summary>Gets the outcome of a refused test.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>Authentication failed for a refused login or permission, otherwise unreachable.</returns>
    private static PanelConnectionOutcome OutcomeOf(CentralNicFailure failure)
    {
        return failure is CentralNicFailure.AuthenticationFailed or CentralNicFailure.AccessDenied
            ? PanelConnectionOutcome.AuthenticationFailed
            : PanelConnectionOutcome.Unreachable;
    }
}
