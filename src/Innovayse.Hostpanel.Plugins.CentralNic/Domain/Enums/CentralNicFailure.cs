namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

/// <summary>
/// What a documented CentralNic Reseller return code means for the plugin. Only codes that state a definite refusal map
/// to a value here; a temporary failure is an exception, never a failure.
/// </summary>
internal enum CentralNicFailure
{
    /// <summary>The account does not hold the domain, contact, zone or forwarding (545).</summary>
    NotFound = 1,

    /// <summary>The domain is already registered (554 on a registration).</summary>
    DomainUnavailable = 2,

    /// <summary>The domain was already renewed (555).</summary>
    AlreadyRenewed = 3,

    /// <summary>The domain is not due for renewal (548) or the maximum period would be exceeded (556).</summary>
    NotDueForRenewal = 4,

    /// <summary>The credit limit of the account is exceeded (546).</summary>
    InsufficientFunds = 5,

    /// <summary>The login or the password was refused (530).</summary>
    AuthenticationFailed = 6,

    /// <summary>The login may not do this, or the caller address is not allowed (531, 535).</summary>
    AccessDenied = 7,

    /// <summary>A parameter value was refused (502, 504, 505, 506, 541, 542, 543).</summary>
    InvalidRequest = 8,

    /// <summary>The state of the object does not allow the operation (532 to 534, 544, 547, 550 to 553, 557).</summary>
    StateConflict = 9,

    /// <summary>The object exists already (540, 562).</summary>
    Duplicate = 10,

    /// <summary>A transfer of the domain is already pending (536).</summary>
    TransferPending = 11,

    /// <summary>A refusal none of the other values describes (549 generic failure, 560, 561, 563, 564).</summary>
    Other = 12,
}
