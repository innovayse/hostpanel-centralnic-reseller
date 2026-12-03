using System.Net;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

/// <summary>An in-process handler that answers every request with one scripted status and body.</summary>
internal sealed class ScriptedHandler : HttpMessageHandler
{
    /// <summary>The status every answer carries.</summary>
    private readonly HttpStatusCode _status;

    /// <summary>The body every answer carries.</summary>
    private readonly string _body;

    /// <summary>Initializes a new instance of the <see cref="ScriptedHandler"/> class.</summary>
    /// <param name="status">The status every answer carries.</param>
    /// <param name="body">The body every answer carries.</param>
    public ScriptedHandler(HttpStatusCode status, string body)
    {
        _status = status;
        _body = body;
    }

    /// <summary>Gets the number of requests received.</summary>
    public int Calls { get; private set; }

    /// <inheritdoc/>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Calls++;
        return Task.FromResult(new HttpResponseMessage(_status)
        {
            RequestMessage = request,
            Content = new StringContent(_body, Encoding.UTF8, "text/plain"),
        });
    }
}
