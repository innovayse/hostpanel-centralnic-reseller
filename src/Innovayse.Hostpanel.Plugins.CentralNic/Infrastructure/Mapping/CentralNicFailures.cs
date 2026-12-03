using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Mapping;

/// <summary>
/// Maps a documented 5xx return code to what it means for the plugin, in this one place. A refusal is decided from the
/// code only, never from the description, which can echo what was sent.
/// </summary>
internal static class CentralNicFailures
{
    /// <summary>The documented refusals, by code.</summary>
    private static readonly Dictionary<int, CentralNicFailure> Refusals = new()
    {
        [502] = CentralNicFailure.InvalidRequest,
        [504] = CentralNicFailure.InvalidRequest,
        [505] = CentralNicFailure.InvalidRequest,
        [506] = CentralNicFailure.InvalidRequest,
        [530] = CentralNicFailure.AuthenticationFailed,
        [531] = CentralNicFailure.AccessDenied,
        [532] = CentralNicFailure.StateConflict,
        [533] = CentralNicFailure.StateConflict,
        [534] = CentralNicFailure.StateConflict,
        [535] = CentralNicFailure.AccessDenied,
        [536] = CentralNicFailure.TransferPending,
        [540] = CentralNicFailure.Duplicate,
        [541] = CentralNicFailure.InvalidRequest,
        [542] = CentralNicFailure.InvalidRequest,
        [543] = CentralNicFailure.InvalidRequest,
        [544] = CentralNicFailure.StateConflict,
        [545] = CentralNicFailure.NotFound,
        [546] = CentralNicFailure.InsufficientFunds,
        [547] = CentralNicFailure.StateConflict,
        [548] = CentralNicFailure.NotDueForRenewal,
        [549] = CentralNicFailure.Other,
        [550] = CentralNicFailure.StateConflict,
        [551] = CentralNicFailure.StateConflict,
        [552] = CentralNicFailure.StateConflict,
        [553] = CentralNicFailure.StateConflict,
        [554] = CentralNicFailure.DomainUnavailable,
        [555] = CentralNicFailure.AlreadyRenewed,
        [556] = CentralNicFailure.NotDueForRenewal,
        [557] = CentralNicFailure.StateConflict,
        [560] = CentralNicFailure.Other,
        [561] = CentralNicFailure.Other,
        [562] = CentralNicFailure.Duplicate,
        [563] = CentralNicFailure.Other,
        [564] = CentralNicFailure.Other,
    };

    /// <summary>Gets what a return code means.</summary>
    /// <param name="code">The return code.</param>
    /// <returns>
    /// The failure, or null for a code that is not a documented refusal: a success, a temporary failure, a closing
    /// server, or a syntax error (500, 501, 503, 507, 508, 509) that means the plugin sent a wrong command.
    /// </returns>
    public static CentralNicFailure? Of(int code)
    {
        return Refusals.TryGetValue(code, out var failure) ? failure : null;
    }
}
