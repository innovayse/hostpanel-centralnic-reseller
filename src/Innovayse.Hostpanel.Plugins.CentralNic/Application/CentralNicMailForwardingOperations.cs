using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.CentralNic.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// The e-mail forwarding rules of a domain, through AddMailFwd, DeleteMailFwd and QueryMailFwdList. Every change reads
/// the forwardings of the zone first, so a repeat is answered as applied.
/// </summary>
/// <remarks>
/// The API has no command that switches forwarding of a domain on or off: a forwarding exists or it does not. So
/// <see cref="SetEmailForwardingAsync"/> answers not supported, and the rules are managed one by one.
/// </remarks>
internal sealed class CentralNicMailForwardingOperations
{
    /// <summary>The commands the plugin sends.</summary>
    private readonly ICentralNicApi _api;

    /// <summary>Reads a domain before an operation on it.</summary>
    private readonly CentralNicDomainLoader _loader;

    /// <summary>Initializes a new instance of the <see cref="CentralNicMailForwardingOperations"/> class.</summary>
    /// <param name="api">The commands the plugin sends.</param>
    /// <param name="loader">Reads a domain before an operation on it.</param>
    public CentralNicMailForwardingOperations(ICentralNicApi api, CentralNicDomainLoader loader)
    {
        _api = api;
        _loader = loader;
    }

    /// <summary>Answers the switch, which the API does not have.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Not supported.</returns>
    public Task<OperationResult<RegistrarRefusalReason>> SetEmailForwardingAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return Task.FromResult(OperationResult<RegistrarRefusalReason>.NotSupported());
    }

    /// <summary>Adds a rule; the same rule already there is applied.</summary>
    /// <param name="context">The account, the domain and the rule.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> AddEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        var read = await ReadAsync(context.Connection, context.Domain.Name, context.Rule.Source, ct);
        if (read.Answer is { } answer)
        {
            return answer;
        }

        var destination = CentralNicMailAddresses.DestinationOf(context.Rule.Destination);
        if (destination is null || read.Loaded is not { } domain || read.Source is not { } source)
        {
            return CentralNicOutcomes.Rejected(RegistrarRefusalReason.Other);
        }

        if (read.Existing is { } existing)
        {
            return existing.DeliversOnlyTo(destination)
                ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
                : CentralNicOutcomes.Rejected(RegistrarRefusalReason.Other);
        }

        return Answer(await _api.AddMailForwardAsync(domain.Connection, source, destination, ct));
    }

    /// <summary>Changes the destination of the rule of a source.</summary>
    /// <param name="context">The account, the domain and the rule with its new destination.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found for a domain or a rule the account does not hold, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> UpdateEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        var read = await ReadAsync(context.Connection, context.Domain.Name, context.Rule.Source, ct);
        if (read.Answer is { } answer)
        {
            return answer;
        }

        var destination = CentralNicMailAddresses.DestinationOf(context.Rule.Destination);
        if (destination is null || read.Loaded is not { } domain || read.Source is not { } source)
        {
            return CentralNicOutcomes.Rejected(RegistrarRefusalReason.Other);
        }

        if (read.Existing is not { } existing)
        {
            return OperationResult<RegistrarRefusalReason>.NotFound();
        }

        if (existing.DeliversOnlyTo(destination))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        // The API has no command that changes a forwarding, so the old one is deleted and the new one added; a failure
        // between the two leaves no forwarding, and the host's retry adds it, because the read then finds none.
        var deleted = await _api.DeleteMailForwardAsync(domain.Connection, source, ct);
        if (deleted.Failure is { } failure && failure != CentralNicFailure.NotFound)
        {
            return CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other);
        }

        return Answer(await _api.AddMailForwardAsync(domain.Connection, source, destination, ct));
    }

    /// <summary>Removes the rule of a source; one already gone is applied.</summary>
    /// <param name="context">The account, the domain and the source.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, applied, not found for an unknown domain, or a refusal.</returns>
    public async Task<OperationResult<RegistrarRefusalReason>> DeleteEmailForwardingRuleAsync(
        RegistrarEmailForwardingRemovalContext context,
        CancellationToken ct)
    {
        var read = await ReadAsync(context.Connection, context.Domain.Name, context.Source, ct);
        if (read.Answer is { } answer)
        {
            return answer;
        }

        if (read.Existing is null || read.Loaded is not { } domain || read.Source is not { } source)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var deleted = await _api.DeleteMailForwardAsync(domain.Connection, source, ct);
        return deleted.Failure switch
        {
            null => OperationResult<RegistrarRefusalReason>.Done(),
            CentralNicFailure.NotFound => OperationResult<RegistrarRefusalReason>.AlreadyDone(),
            { } failure => CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other),
        };
    }

    /// <summary>Reads the domain and the forwarding of a source.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="source">The source as the host stores it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What was read, or the answer when the domain, the source or the list stops the operation.</returns>
    private async Task<CentralNicForwardingRead> ReadAsync(
        RegistrarConnection connection,
        string name,
        string source,
        CancellationToken ct)
    {
        var loaded = await _loader.LoadAsync(connection, name, ct);
        if (loaded.Value is not { } domain)
        {
            return CentralNicForwardingRead.Stop(
                CentralNicOutcomes.NotRead(loaded.Failure));
        }

        var address = CentralNicMailAddresses.SourceOf(source, domain.Domain);
        if (address is null)
        {
            return CentralNicForwardingRead.Stop(CentralNicOutcomes.Rejected(RegistrarRefusalReason.Other));
        }

        var list = await _api.QueryMailForwardsAsync(domain.Connection, domain.Domain, ct);
        if (list.Value is not { } forwards)
        {
            return list.Failure == CentralNicFailure.NotFound
                ? new CentralNicForwardingRead(null, domain, address, null)
                : CentralNicForwardingRead.Stop(
                    CentralNicOutcomes.NotRead(list.Failure));
        }

        return new CentralNicForwardingRead(null, domain, address, forwards.FirstOrDefault(f => f.IsFrom(address)));
    }

    /// <summary>Answers a forwarding change.</summary>
    /// <param name="result">What the API answered.</param>
    /// <returns>Done, or the refusal.</returns>
    private static OperationResult<RegistrarRefusalReason> Answer(CentralNicResult result)
    {
        return result.Failure is { } failure
            ? CentralNicOutcomes.ActionFailure(failure, RegistrarRefusalReason.Other)
            : OperationResult<RegistrarRefusalReason>.Done();
    }
}
