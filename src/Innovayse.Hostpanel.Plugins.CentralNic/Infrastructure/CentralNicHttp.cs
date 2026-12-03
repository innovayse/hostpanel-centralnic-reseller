using System.Net;
using System.Text;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;
using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Mapping;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure;

/// <summary>
/// Sends a command over the host's transport and reads the reply block within limits. Every request is built here, so
/// the login and the password travel in the form body of an HTTPS POST and nowhere else: never in the address, where a
/// proxy or a server log would keep them.
/// </summary>
/// <remarks>
/// <para>
/// The documentation shows the parameters of the HTTP API in the query of a URL. The plugin sends the same parameters
/// as an <c>application/x-www-form-urlencoded</c> body instead, as the vendor's own SDKs do, so the credentials never
/// appear in an address; the README lists this under the assumptions to verify in OT&amp;E.
/// </para>
/// <para>
/// The whole call runs under one deadline, an answer longer than <see cref="CentralNicLimits.MaxResponseBytes"/> is
/// not read to the end, and an answer from another host is not trusted. A temporary return code (4xx), a closing server
/// (520, 521), HTTP 429 or 5xx, a missed deadline and a transport failure leave the result unknown, so they throw;
/// nothing here retries, because the host retries an operation and every operation reads before it changes anything.
/// </para>
/// </remarks>
internal sealed class CentralNicHttp
{
    /// <summary>The host's transport, the only way the plugin reaches the API.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>The bounded send and read the SDK provides, on the clock the deadline runs on.</summary>
    private readonly PluginHttp _http;

    /// <summary>The longest a whole call may take.</summary>
    private readonly TimeSpan _deadline;

    /// <summary>The clock the deadline runs on, so a test can move it.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes a new instance of the <see cref="CentralNicHttp"/> class.</summary>
    /// <param name="transport">The host's transport.</param>
    /// <param name="deadline">The longest a whole call may take.</param>
    /// <param name="time">The clock the deadline runs on.</param>
    public CentralNicHttp(IPanelTransport transport, TimeSpan deadline, TimeProvider time)
    {
        _transport = transport;
        _http = new PluginHttp(time);
        _deadline = deadline;
        _time = time;
    }

    /// <summary>Sends a command and reads the reply.</summary>
    /// <param name="connection">The account; its login and password go in the form body.</param>
    /// <param name="call">The command.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A reply whose code is a success or a documented refusal.</returns>
    /// <exception cref="CentralNicUnavailableException">
    /// The API answered a temporary code, HTTP 429 or 5xx, could not be reached, or did not finish before the deadline.
    /// </exception>
    /// <exception cref="CentralNicUnexpectedReplyException">
    /// The answer is too long, came from another host, carries no reply block, or a code that is neither a success nor
    /// a documented refusal.
    /// </exception>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    public async Task<CentralNicReply> SendAsync(
        CentralNicConnection connection,
        CentralNicCall call,
        CancellationToken ct)
    {
        var started = _time.GetTimestamp();
        string body;
        try
        {
            // The client is not disposed: the host owns the connection pool behind it.
            var client = _transport.CreateClient();
            using var request = Build(connection, call);
            using var response = await _http.SendAsync(client, request, Remaining(started), ct);
            PluginHttp.EnsureFinalHost(response, connection.BaseUri);
            if (response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500)
            {
                throw new CentralNicUnavailableException(
                    call.Command,
                    CentralNicUnavailableKind.ServerError,
                    (int)response.StatusCode);
            }

            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new CentralNicUnexpectedReplyException(call.Command, "the HTTP status is not 200");
            }

            var bytes = await _http.ReadBoundedAsync(
                response,
                CentralNicLimits.MaxResponseBytes,
                Remaining(started),
                ct);
            body = Encoding.UTF8.GetString(bytes);
        }
        catch (PluginHttpException exception)
        {
            throw Translate(exception, call.Command);
        }

        var reply = CentralNicReplyParser.Parse(body)
            ?? throw new CentralNicUnexpectedReplyException(call.Command, "the answer carries no return code");
        return Screen(reply, call.Command);
    }

    /// <summary>Lets a success or a documented refusal through and throws for every other code.</summary>
    /// <param name="reply">The reply.</param>
    /// <param name="command">The command.</param>
    /// <returns>The reply.</returns>
    /// <exception cref="CentralNicUnavailableException">The code is temporary or the server is closing.</exception>
    /// <exception cref="CentralNicUnexpectedReplyException">
    /// The code is not documented as a success or a refusal.
    /// </exception>
    private static CentralNicReply Screen(CentralNicReply reply, string command)
    {
        var code = reply.Code;
        if (code is >= CentralNicReturnCodes.FirstSuccess and <= CentralNicReturnCodes.LastSuccess)
        {
            return reply;
        }

        if (code is >= CentralNicReturnCodes.FirstTemporary and <= CentralNicReturnCodes.LastTemporary)
        {
            var kind = code == CentralNicReturnCodes.AbuseDetected
                ? CentralNicUnavailableKind.AbuseLock
                : CentralNicUnavailableKind.TemporaryFailure;
            throw new CentralNicUnavailableException(command, kind, code);
        }

        if (code is CentralNicReturnCodes.ServerClosing or CentralNicReturnCodes.TooManySessions)
        {
            throw new CentralNicUnavailableException(command, CentralNicUnavailableKind.TemporaryFailure, code);
        }

        return CentralNicFailures.Of(code) is null
            ? throw new CentralNicUnexpectedReplyException(command, $"return code {code} is not a documented refusal")
            : reply;
    }

    /// <summary>Works out how much of the deadline of the call is left.</summary>
    /// <param name="started">The timestamp of the clock when the call began.</param>
    /// <returns>The time left, at least one tick, so a spent deadline fails the next step as a timeout.</returns>
    private TimeSpan Remaining(long started)
    {
        var left = _deadline - _time.GetElapsedTime(started);
        return left > TimeSpan.Zero ? left : TimeSpan.FromTicks(1);
    }

    /// <summary>Maps the fault of the SDK's HTTP helper to the plugin's own error, in this one place.</summary>
    /// <param name="exception">The fault; its message has no address, query or header.</param>
    /// <param name="command">The command.</param>
    /// <returns>The exception to throw, without the fault as its cause.</returns>
    private static Exception Translate(PluginHttpException exception, string command)
    {
        return exception.Fault switch
        {
            PluginHttpFault.TooLarge => new CentralNicUnexpectedReplyException(
                command,
                "the answer is longer than the limit"),
            PluginHttpFault.UnexpectedHost => new CentralNicUnexpectedReplyException(
                command,
                "the answer did not come from the API host"),
            PluginHttpFault.TimedOut => new CentralNicUnavailableException(
                command,
                CentralNicUnavailableKind.Timeout,
                null),
            _ => new CentralNicUnavailableException(command, CentralNicUnavailableKind.Unreachable, null),
        };
    }

    /// <summary>Builds the POST request of a command.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="call">The command.</param>
    /// <returns>The request, which the caller disposes.</returns>
    private static HttpRequestMessage Build(CentralNicConnection connection, CentralNicCall call)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new(CentralNicParameters.Login, connection.Login),
            new(CentralNicParameters.Password, connection.Password),
        };
        if (connection.Environment == CentralNicEnvironment.Ote)
        {
            fields.Add(new(CentralNicParameters.OperationMode, CentralNicEndpoints.OteOperationMode));
        }

        fields.Add(new(CentralNicParameters.Command, call.Command));
        fields.AddRange(call.Parameters);
        return new HttpRequestMessage(HttpMethod.Post, new Uri(connection.BaseUri, CentralNicEndpoints.CallPath))
        {
            Content = new FormUrlEncodedContent(fields),
        };
    }
}
