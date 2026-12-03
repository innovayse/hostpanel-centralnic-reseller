using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>What a forwarding operation read before its change.</summary>
/// <param name="Answer">The answer when the read already decides the operation, otherwise null.</param>
/// <param name="Loaded">The domain, when it was read.</param>
/// <param name="Source">The full source address, when it is valid. Personal data.</param>
/// <param name="Existing">The forwarding of that source, or null when there is none.</param>
internal sealed record CentralNicForwardingRead(
    OperationResult<RegistrarRefusalReason>? Answer,
    CentralNicLoaded? Loaded,
    string? Source,
    CentralNicMailForward? Existing)
{
    /// <summary>Builds the read of an operation the read already decided.</summary>
    /// <param name="answer">The answer.</param>
    /// <returns>The read.</returns>
    public static CentralNicForwardingRead Stop(OperationResult<RegistrarRefusalReason> answer)
    {
        return new CentralNicForwardingRead(answer, null, null, null);
    }
}
