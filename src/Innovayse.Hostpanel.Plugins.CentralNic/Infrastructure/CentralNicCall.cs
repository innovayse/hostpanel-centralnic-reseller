using System.Text;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure;

/// <summary>One command to CentralNic Reseller, ready to be sent.</summary>
/// <param name="Command">The command name, one of the documented command constants.</param>
/// <param name="Parameters">The parameters after the command, in order. They can carry personal data.</param>
internal sealed record CentralNicCall(string Command, IReadOnlyList<KeyValuePair<string, string>> Parameters)
{
    /// <summary>Prints the record without its parameters, which carry a domain and personal data.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Command = ").Append(Command);
        builder.Append(", Parameters = ").Append(Parameters.Count);
        return true;
    }
}
