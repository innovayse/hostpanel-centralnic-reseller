using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>One e-mail forwarding of a zone, as QueryMailFwdList answers it.</summary>
/// <param name="From">The forwarded address (<c>FROM</c>). Personal data.</param>
/// <param name="To">The addresses mail is delivered to (<c>TO</c>, a comma separated list). Personal data.</param>
internal sealed record CentralNicMailForward(string From, IReadOnlyList<string> To)
{
    /// <summary>Tells whether the forwarding has a source, compared without regard to case.</summary>
    /// <param name="address">The full source address.</param>
    /// <returns>True when it is this forwarding's source.</returns>
    public bool IsFrom(string address)
    {
        return string.Equals(From, address, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Tells whether the forwarding delivers to exactly one destination.</summary>
    /// <param name="destination">The destination address.</param>
    /// <returns>True when that is the only destination, compared without regard to case.</returns>
    public bool DeliversOnlyTo(string destination)
    {
        return To.Count == 1 && string.Equals(To[0], destination, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Prints the record without the addresses.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("From = ").Append(SecretMask.Text);
        builder.Append(", To = ").Append(To.Count).Append(" addresses");
        return true;
    }
}
