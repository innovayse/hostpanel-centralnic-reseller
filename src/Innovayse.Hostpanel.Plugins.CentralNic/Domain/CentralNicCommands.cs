namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>
/// The names of the CentralNic Reseller API commands the plugin sends, as documented under
/// kb.centralnicreseller.com/api/api-command/. They also name the operation in an error message or a log line.
/// </summary>
internal static class CentralNicCommands
{
    /// <summary>Checks whether a domain can be registered (code 210 free, 211 taken).</summary>
    public const string CheckDomain = "CheckDomain";

    /// <summary>Registers a domain.</summary>
    public const string AddDomain = "AddDomain";

    /// <summary>Requests or cancels an incoming transfer, by its <c>action</c>.</summary>
    public const string TransferDomain = "TransferDomain";

    /// <summary>Renews a domain for a period, guarded by its current expiry year.</summary>
    public const string RenewDomain = "RenewDomain";

    /// <summary>Reads a domain the account holds.</summary>
    public const string StatusDomain = "StatusDomain";

    /// <summary>Reads the incoming transfer of a domain.</summary>
    public const string StatusDomainTransfer = "StatusDomainTransfer";

    /// <summary>Changes the nameservers, the transfer lock or the contacts of a domain.</summary>
    public const string ModifyDomain = "ModifyDomain";

    /// <summary>Sets the authorization code of a domain.</summary>
    public const string SetAuthCode = "SetAuthCode";

    /// <summary>Sets the renewal mode of a domain.</summary>
    public const string SetDomainRenewalMode = "SetDomainRenewalMode";

    /// <summary>Creates a contact handle.</summary>
    public const string AddContact = "AddContact";

    /// <summary>Reads a contact handle.</summary>
    public const string StatusContact = "StatusContact";

    /// <summary>Lists the domains of the account.</summary>
    public const string QueryDomainList = "QueryDomainList";

    /// <summary>Lists the zones of the account with their prices.</summary>
    public const string QueryZoneList = "QueryZoneList";

    /// <summary>Creates a DNS zone.</summary>
    public const string AddDnsZone = "AddDNSZone";

    /// <summary>Adds and removes records of a DNS zone.</summary>
    public const string ModifyDnsZone = "ModifyDNSZone";

    /// <summary>Deletes a DNS zone.</summary>
    public const string DeleteDnsZone = "DeleteDNSZone";

    /// <summary>Reads a DNS zone.</summary>
    public const string StatusDnsZone = "StatusDNSZone";

    /// <summary>Lists the records of a DNS zone.</summary>
    public const string QueryDnsZoneRecordList = "QueryDNSZoneRRList";

    /// <summary>Adds an e-mail forwarding.</summary>
    public const string AddMailForward = "AddMailFwd";

    /// <summary>Deletes an e-mail forwarding.</summary>
    public const string DeleteMailForward = "DeleteMailFwd";

    /// <summary>Lists the e-mail forwardings of a zone.</summary>
    public const string QueryMailForwardList = "QueryMailFwdList";
}
