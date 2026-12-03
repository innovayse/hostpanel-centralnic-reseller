namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

/// <summary>Why CentralNic Reseller gave no answer the plugin can act on.</summary>
internal enum CentralNicUnavailableKind
{
    /// <summary>A documented temporary failure: 420, 421 or 423, or a closing server (520, 521).</summary>
    TemporaryFailure = 1,

    /// <summary>Abuse was detected and the account is locked for a few minutes (422).</summary>
    AbuseLock = 2,

    /// <summary>The HTTP server failed (HTTP 429 or 5xx).</summary>
    ServerError = 3,

    /// <summary>The answer did not finish before the deadline.</summary>
    Timeout = 4,

    /// <summary>The transport could not reach the API.</summary>
    Unreachable = 5,
}
