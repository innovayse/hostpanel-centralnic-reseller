using System.Text;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

/// <summary>
/// Writes reply blocks in the plain text shape of the HTTP API (<c>[RESPONSE]</c>, <c>code = ...</c>,
/// <c>description = ...</c>, <c>property[NAME][n] = ...</c>, <c>EOF</c>), with the descriptions of the documented
/// return
/// code list (kb.centralnicreseller.com/api/return-codes), so every fake answer looks like one from the documentation.
/// </summary>
internal static class ReplyBlocks
{
    /// <summary>The documented description of each return code the fake answers.</summary>
    private static readonly Dictionary<int, string> Descriptions = new()
    {
        [200] = "Command completed successfully",
        [210] = "Domain name available",
        [211] = "Domain name not available",
        [421] = "Server-side failure; retry",
        [422] = "Abuse detected; account temporarily locked",
        [500] = "Unrecognized command name",
        [504] = "Required attribute missing",
        [505] = "Attribute value has invalid syntax",
        [530] = "Authentication failed",
        [531] = "Authorization failed",
        [536] = "Domain already flagged for transfer",
        [541] = "Invalid attribute value",
        [545] = "Referenced entity not found",
        [546] = "Credit limit exceeded",
        [549] = "Generic command failure",
        [554] = "Domain already registered",
        [555] = "Domain already renewed",
        [562] = "Email address already set up for forwarding",
    };

    /// <summary>Writes a reply block.</summary>
    /// <param name="code">The return code.</param>
    /// <param name="properties">The properties, each with its values in index order.</param>
    /// <returns>The body.</returns>
    public static string Block(int code, params (string Name, string[] Values)[] properties)
    {
        var builder = new StringBuilder();
        builder.Append("[RESPONSE]\n");
        builder.Append("code = ").Append(code).Append('\n');
        var description = Descriptions.GetValueOrDefault(code, "Generic command failure");
        builder.Append("description = ").Append(description).Append('\n');
        builder.Append("queuetime = 0\n");
        builder.Append("runtime = 0.012\n");
        foreach (var (name, values) in properties)
        {
            for (var index = 0; index < values.Length; index++)
            {
                builder.Append("property[").Append(name).Append("][").Append(index).Append("] = ")
                    .Append(values[index]).Append('\n');
            }
        }

        builder.Append("EOF\n");
        return builder.ToString();
    }

    /// <summary>Builds one property for <see cref="Block"/>.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="values">The values in index order.</param>
    /// <returns>The property.</returns>
    public static (string Name, string[] Values) Property(string name, params string[] values)
    {
        return (name, values);
    }
}
