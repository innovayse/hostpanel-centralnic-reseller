namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>The contact handles of the four roles of a domain, as CentralNic Reseller names them.</summary>
/// <param name="Owner">The handle of the registrant (<c>ownercontact0</c>).</param>
/// <param name="Admin">The handle of the administrative contact (<c>admincontact0</c>).</param>
/// <param name="Tech">The handle of the technical contact (<c>techcontact0</c>).</param>
/// <param name="Billing">The handle of the billing contact (<c>billingcontact0</c>).</param>
internal sealed record CentralNicRoleHandles(string Owner, string Admin, string Tech, string Billing);
