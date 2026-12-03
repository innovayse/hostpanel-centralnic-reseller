using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>A record of a zone with the line the API wrote for it, so a removal sends back exactly that line.</summary>
/// <param name="Record">The record in the host's terms.</param>
/// <param name="Line">The resource record line as QueryDNSZoneRRList answered it.</param>
internal sealed record CentralNicZoneRecord(RegistrarDnsRecord Record, string Line);
