namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>How many domains the account holds, as the <c>TOTAL</c> of QueryDomainList answers it.</summary>
/// <param name="Total">The number of domains, or null when the answer carried no readable total.</param>
internal sealed record CentralNicDomainCount(int? Total);
