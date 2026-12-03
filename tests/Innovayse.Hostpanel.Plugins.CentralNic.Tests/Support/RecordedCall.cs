namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

/// <summary>One request the fake API received, as the plugin sent it.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Uri">The full address, query included.</param>
/// <param name="ContentType">The media type of the body, or an empty text.</param>
/// <param name="Body">The body as text, or an empty text.</param>
/// <param name="Fields">The form fields of the body, by name without regard to case.</param>
internal sealed record RecordedCall(
    HttpMethod Method,
    Uri Uri,
    string ContentType,
    string Body,
    IReadOnlyDictionary<string, string> Fields)
{
    /// <summary>Gets the command of the call.</summary>
    public string Command => Fields.GetValueOrDefault("command", string.Empty);

    /// <summary>Gets a field.</summary>
    /// <param name="name">The field name.</param>
    /// <returns>The value, or null when the field was not sent.</returns>
    public string? Field(string name)
    {
        return Fields.TryGetValue(name, out var value) ? value : null;
    }
}
