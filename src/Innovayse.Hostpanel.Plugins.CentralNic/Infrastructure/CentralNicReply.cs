using System.Text;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure;

/// <summary>A reply block the API answered, read by <see cref="CentralNicReplyParser"/>.</summary>
/// <param name="Code">The return code.</param>
/// <param name="Properties">
/// The properties by name, compared without regard to case, each a list in index order. They can carry personal data
/// and the authorization code, so they are never printed or logged.
/// </param>
internal sealed record CentralNicReply(int Code, IReadOnlyDictionary<string, IReadOnlyList<string>> Properties)
{
    /// <summary>Gets every value of a property.</summary>
    /// <param name="name">The property name.</param>
    /// <returns>The values in index order; empty when the property is missing.</returns>
    public IReadOnlyList<string> All(string name)
    {
        return Properties.TryGetValue(name, out var values) ? values : [];
    }

    /// <summary>Gets the first value of a property.</summary>
    /// <param name="name">The property name.</param>
    /// <returns>The value at index 0, trimmed, or null when the property is missing or empty.</returns>
    public string? First(string name)
    {
        var values = All(name);
        return values.Count > 0 && !string.IsNullOrWhiteSpace(values[0]) ? values[0].Trim() : null;
    }

    /// <summary>Gets the value of a property at an index.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="index">The row.</param>
    /// <returns>The value, trimmed, or null when the property has no such row or it is empty.</returns>
    public string? At(string name, int index)
    {
        var values = All(name);
        return index < values.Count && !string.IsNullOrWhiteSpace(values[index]) ? values[index].Trim() : null;
    }

    /// <summary>Prints the record without its properties.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Code = ").Append(Code);
        builder.Append(", Properties = ").Append(Properties.Count);
        return true;
    }
}
