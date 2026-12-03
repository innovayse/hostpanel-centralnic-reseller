using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>An incoming transfer ready to be sent with TransferDomain and <c>action=REQUEST</c>.</summary>
/// <param name="Domain">The normalized domain name.</param>
/// <param name="AuthCode">The authorization code (<c>auth</c>). A secret: never printed.</param>
/// <param name="Years">The period in years (<c>period</c>), 1 to 10.</param>
/// <param name="Contacts">The contact handles of the four roles, which some zones need with a transfer.</param>
internal sealed record CentralNicTransferOrder(
    string Domain,
    string AuthCode,
    int Years,
    CentralNicRoleHandles Contacts)
{
    /// <summary>Prints the record without its authorization code.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Domain = ").Append(Domain);
        builder.Append(", AuthCode = ").Append(SecretMask.Text);
        builder.Append(", Years = ").Append(Years);
        return true;
    }
}
