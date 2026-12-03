using Innovayse.Hostpanel.Plugins.CentralNic.Domain;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>A domain the account holds, read before a change, with the checked account it was read with.</summary>
/// <param name="Connection">The checked account.</param>
/// <param name="Info">The domain as StatusDomain answered it.</param>
internal sealed record CentralNicLoaded(CentralNicConnection Connection, CentralNicDomainInfo Info)
{
    /// <summary>Gets the normalized domain name.</summary>
    public string Domain => Info.Name;
}
