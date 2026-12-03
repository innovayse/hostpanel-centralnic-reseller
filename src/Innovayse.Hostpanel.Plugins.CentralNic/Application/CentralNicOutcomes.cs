using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>The one place a failure of CentralNic Reseller becomes an outcome of the SDK.</summary>
internal static class CentralNicOutcomes
{
    /// <summary>Gets the SDK's refusal reason for a failure.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a refused parameter value means for the operation that sent it.</param>
    /// <returns>
    /// The reason. A missing object is answered before this is asked, so it is the generic reason here.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="failure"/> is not a defined value.</exception>
    public static RegistrarRefusalReason ReasonOf(CentralNicFailure failure, RegistrarRefusalReason whenInvalid)
    {
        return failure switch
        {
            CentralNicFailure.DomainUnavailable => RegistrarRefusalReason.DomainUnavailable,
            CentralNicFailure.InsufficientFunds => RegistrarRefusalReason.InsufficientFunds,
            CentralNicFailure.AuthenticationFailed => RegistrarRefusalReason.AccessDenied,
            CentralNicFailure.AccessDenied => RegistrarRefusalReason.AccessDenied,
            CentralNicFailure.InvalidRequest => whenInvalid,
            CentralNicFailure.TransferPending => RegistrarRefusalReason.TransferNotAllowed,
            CentralNicFailure.NotFound => RegistrarRefusalReason.Other,
            CentralNicFailure.AlreadyRenewed => RegistrarRefusalReason.Other,
            CentralNicFailure.NotDueForRenewal => RegistrarRefusalReason.Other,
            CentralNicFailure.StateConflict => RegistrarRefusalReason.Other,
            CentralNicFailure.Duplicate => RegistrarRefusalReason.Other,
            CentralNicFailure.Other => RegistrarRefusalReason.Other,
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Not a CentralNic failure."),
        };
    }

    /// <summary>Answers a value operation with a refusal, never with not found.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a refused parameter value means for the operation.</param>
    /// <returns>A refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> Refused<T>(
        CentralNicFailure failure,
        RegistrarRefusalReason whenInvalid)
        where T : class
    {
        return ValueResult<T, RegistrarRefusalReason>.Refused(ReasonOf(failure, whenInvalid));
    }

    /// <summary>Answers a value operation with what the API refused.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a refused parameter value means for the operation.</param>
    /// <returns>Not found for an object the account does not hold, otherwise a refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> ValueFailure<T>(
        CentralNicFailure failure,
        RegistrarRefusalReason whenInvalid)
        where T : class
    {
        return failure == CentralNicFailure.NotFound
            ? ValueResult<T, RegistrarRefusalReason>.NotFound()
            : Refused<T>(failure, whenInvalid);
    }

    /// <summary>Answers a change with what the API refused.</summary>
    /// <param name="failure">The failure.</param>
    /// <param name="whenInvalid">What a refused parameter value means for the operation.</param>
    /// <returns>Not found for an object the account does not hold, otherwise a refusal.</returns>
    public static OperationResult<RegistrarRefusalReason> ActionFailure(
        CentralNicFailure failure,
        RegistrarRefusalReason whenInvalid)
    {
        return failure == CentralNicFailure.NotFound
            ? OperationResult<RegistrarRefusalReason>.NotFound()
            : OperationResult<RegistrarRefusalReason>.Refused(ReasonOf(failure, whenInvalid));
    }

    /// <summary>Answers a change on a domain that could not be read.</summary>
    /// <param name="failure">Why the read failed, or null for an unknown reason.</param>
    /// <returns>Not found for a domain the account does not hold, otherwise a refusal.</returns>
    public static OperationResult<RegistrarRefusalReason> NotRead(CentralNicFailure? failure)
    {
        return ActionFailure(failure ?? CentralNicFailure.Other, RegistrarRefusalReason.Other);
    }

    /// <summary>Answers a change that was refused before anything was sent.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>A refusal.</returns>
    public static OperationResult<RegistrarRefusalReason> Rejected(RegistrarRefusalReason reason)
    {
        return OperationResult<RegistrarRefusalReason>.Refused(reason);
    }
}
