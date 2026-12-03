using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// CentralNic Reseller gave no answer the plugin can act on: a temporary return code, an HTTP failure, a missed
/// deadline or no connection. Whether the command took effect is not known, so the plugin throws and the host
/// retries; an order stays pending and is never reported as done. Every operation reads first, so the retry is safe.
/// The message names the command and the code, never the request, the response body or the cause of a transport
/// failure.
/// </summary>
internal sealed class CentralNicUnavailableException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="CentralNicUnavailableException"/> class.</summary>
    /// <param name="command">The command, one of <see cref="CentralNicCommands"/>.</param>
    /// <param name="kind">Why no answer came.</param>
    /// <param name="code">The API return code or the HTTP status, or null when no answer arrived.</param>
    public CentralNicUnavailableException(string command, CentralNicUnavailableKind kind, int? code)
        : base(Describe(command, code))
    {
        Kind = kind;
        Code = code;
    }

    /// <summary>Gets why no answer came.</summary>
    public CentralNicUnavailableKind Kind { get; }

    /// <summary>Gets the API return code or HTTP status, or null when no answer arrived.</summary>
    public int? Code { get; }

    /// <summary>Writes the message.</summary>
    /// <param name="command">The command.</param>
    /// <param name="code">The code, or null.</param>
    /// <returns>The message.</returns>
    private static string Describe(string command, int? code)
    {
        return code is { } value
            ? $"CentralNic Reseller answered {command} with code {value} and the result is not known."
            : $"CentralNic Reseller gave no answer to {command} and the result is not known.";
    }
}
