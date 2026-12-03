namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>A registration ready to be sent with AddDomain.</summary>
/// <param name="Domain">The normalized domain name.</param>
/// <param name="Years">The period in years (<c>period</c>), 1 to 10.</param>
/// <param name="Nameservers">The normalized nameservers, 2 to 13 (<c>nameserver0</c> to <c>nameserver12</c>).</param>
/// <param name="Contacts">The contact handles of the four roles.</param>
internal sealed record CentralNicRegistration(
    string Domain,
    int Years,
    IReadOnlyList<string> Nameservers,
    CentralNicRoleHandles Contacts);
