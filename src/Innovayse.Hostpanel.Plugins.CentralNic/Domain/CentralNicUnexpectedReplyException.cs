namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// CentralNic Reseller answered something the plugin does not understand: no reply block, an undocumented return code,
/// a command error that means the plugin sent a wrong command, or a property a success must carry is missing. The
/// result is not known, so the plugin throws. The message names the command and the reason, never the body.
/// </summary>
internal sealed class CentralNicUnexpectedReplyException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="CentralNicUnexpectedReplyException"/> class.</summary>
    /// <param name="command">The command, one of <see cref="CentralNicCommands"/>.</param>
    /// <param name="reason">What was wrong, in words of the plugin, without any text of the answer.</param>
    public CentralNicUnexpectedReplyException(string command, string reason)
        : base($"CentralNic Reseller answered {command} in a way the plugin does not understand: {reason}.")
    {
    }
}
