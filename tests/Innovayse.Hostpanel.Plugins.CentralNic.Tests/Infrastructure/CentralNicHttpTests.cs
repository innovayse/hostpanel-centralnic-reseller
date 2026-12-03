using System.Net;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;
using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure;
using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Mapping;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Infrastructure;

/// <summary>The HTTP layer: the request it builds and how it treats each kind of answer.</summary>
public sealed class CentralNicHttpTests
{
    /// <summary>A command with no parameters.</summary>
    private static readonly CentralNicCall Call = new(CentralNicCommands.QueryDomainList, []);

    /// <summary>Builds the checked connection of the harness account.</summary>
    /// <param name="testMode">Whether the OT&amp;E system is asked for.</param>
    /// <returns>The connection.</returns>
    private static CentralNicConnection Connection(bool testMode = false)
    {
        return CentralNicConnection.TryCreate(CentralNicHarness.Connection(testMode))
            ?? throw new InvalidOperationException("The test account is not usable.");
    }

    /// <summary>Builds the HTTP layer over a handler.</summary>
    /// <param name="handler">The handler.</param>
    /// <returns>The layer.</returns>
    private static CentralNicHttp Over(HttpMessageHandler handler)
    {
        return new CentralNicHttp(
            new FakeTransport(handler),
            CentralNicHarness.Deadline,
            new FakeTimeProvider(CentralNicHarness.Now));
    }

    /// <summary>
    /// The command goes as an HTTPS POST form to /api/call, with the login and the password in the body and nothing in
    /// the address, so no proxy or server log can keep them.
    /// </summary>
    [Fact]
    public async Task SendAsync_PostsTheCredentialsInTheBodyOnly()
    {
        var server = new FakeCentralNicServer(CentralNicHarness.Login, CentralNicHarness.Password);

        await Over(server).SendAsync(Connection(), Call, CancellationToken.None);

        var request = Assert.Single(server.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.rrpproxy.net/api/call", request.Uri.ToString());
        Assert.Equal("application/x-www-form-urlencoded", request.ContentType);
        Assert.Equal(CentralNicHarness.Login, request.Field("s_login"));
        Assert.Equal(CentralNicHarness.Password, request.Field("s_pw"));
        Assert.Null(request.Field("s_opmode"));
        Assert.Equal("QueryDomainList", request.Command);
        Assert.DoesNotContain("pw", request.Uri.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>In test mode the OT&amp;E host is called and every command carries <c>s_opmode=OTE</c>.</summary>
    [Fact]
    public async Task SendAsync_TestMode_CallsTheOteSystem()
    {
        var server = new FakeCentralNicServer(CentralNicHarness.Login, CentralNicHarness.Password);

        await Over(server).SendAsync(Connection(testMode: true), Call, CancellationToken.None);

        var request = Assert.Single(server.Requests);
        Assert.Equal("api-ote.rrpproxy.net", request.Uri.Host);
        Assert.Equal("OTE", request.Field("s_opmode"));
    }

    /// <summary>A temporary return code leaves the result unknown, so it throws with the code.</summary>
    /// <param name="code">The code.</param>
    /// <param name="kind">The expected kind.</param>
    [Theory]
    [InlineData(421, CentralNicUnavailableKind.TemporaryFailure)]
    [InlineData(422, CentralNicUnavailableKind.AbuseLock)]
    [InlineData(521, CentralNicUnavailableKind.TemporaryFailure)]
    public async Task SendAsync_TemporaryCode_Throws(int code, CentralNicUnavailableKind kind)
    {
        var http = Over(new ScriptedHandler(HttpStatusCode.OK, ReplyBlocks.Block(code)));

        var error = await Assert.ThrowsAsync<CentralNicUnavailableException>(
            () => http.SendAsync(Connection(), Call, CancellationToken.None));

        Assert.Equal(kind, error.Kind);
        Assert.Equal(code, error.Code);
    }

    /// <summary>HTTP 503 is a server failure, not an answer.</summary>
    [Fact]
    public async Task SendAsync_ServerError_Throws()
    {
        var http = Over(new ScriptedHandler(HttpStatusCode.ServiceUnavailable, "busy"));

        var error = await Assert.ThrowsAsync<CentralNicUnavailableException>(
            () => http.SendAsync(Connection(), Call, CancellationToken.None));

        Assert.Equal(CentralNicUnavailableKind.ServerError, error.Kind);
    }

    /// <summary>A syntax error code means the plugin sent a wrong command, and an HTML page is no reply.</summary>
    /// <param name="body">The body.</param>
    [Theory]
    [InlineData("[RESPONSE]\ncode = 500\ndescription = Unrecognized command name\nEOF\n")]
    [InlineData("<html><body>maintenance</body></html>")]
    public async Task SendAsync_AnswerNotUnderstood_ThrowsUnexpected(string body)
    {
        var http = Over(new ScriptedHandler(HttpStatusCode.OK, body));

        await Assert.ThrowsAsync<CentralNicUnexpectedReplyException>(
            () => http.SendAsync(Connection(), Call, CancellationToken.None));
    }

    /// <summary>A documented refusal is passed on as a reply for the client to map.</summary>
    [Fact]
    public async Task SendAsync_DocumentedRefusal_IsAReply()
    {
        var http = Over(new ScriptedHandler(HttpStatusCode.OK, ReplyBlocks.Block(546)));

        var reply = await http.SendAsync(Connection(), Call, CancellationToken.None);

        Assert.Equal(546, reply.Code);
    }

    /// <summary>Every documented refusal maps to a failure; a success, a temporary or a syntax code does not.</summary>
    [Fact]
    public void Failures_MapTheDocumentedRefusalsOnly()
    {
        Assert.Equal(CentralNicFailure.NotFound, CentralNicFailures.Of(545));
        Assert.Equal(CentralNicFailure.InsufficientFunds, CentralNicFailures.Of(546));
        Assert.Equal(CentralNicFailure.AuthenticationFailed, CentralNicFailures.Of(530));
        Assert.Equal(CentralNicFailure.DomainUnavailable, CentralNicFailures.Of(554));
        Assert.Equal(CentralNicFailure.TransferPending, CentralNicFailures.Of(536));
        Assert.Null(CentralNicFailures.Of(200));
        Assert.Null(CentralNicFailures.Of(421));
        Assert.Null(CentralNicFailures.Of(500));
    }

    /// <summary>
    /// An answer that does not arrive before the deadline throws a timeout, and the cause is not kept.
    /// </summary>
    [Fact]
    public async Task SendAsync_NoAnswerBeforeTheDeadline_ThrowsTimeout()
    {
        var harness = new CentralNicHarness();
        harness.Server.Stall(CentralNicCommands.QueryDomainList);
        var http = new CentralNicHttp(new FakeTransport(harness.Server), CentralNicHarness.Deadline, harness.Time);

        var pending = http.SendAsync(Connection(), Call, CancellationToken.None);
        harness.Time.Advance(CentralNicHarness.Deadline + TimeSpan.FromSeconds(1));
        var error = await Assert.ThrowsAsync<CentralNicUnavailableException>(() => pending);

        Assert.Equal(CentralNicUnavailableKind.Timeout, error.Kind);
        Assert.Null(error.InnerException);
    }
}
