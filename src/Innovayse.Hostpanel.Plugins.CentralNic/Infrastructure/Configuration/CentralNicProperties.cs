namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Configuration;

/// <summary>
/// The documented response property names the plugin reads, upper case. The official parser of the vendor's SDKs
/// compares property names without regard to case, and so does <see cref="CentralNicReply"/>.
/// </summary>
internal static class CentralNicProperties
{
    /// <summary>The status words of a domain (StatusDomain).</summary>
    public const string Status = "STATUS";

    /// <summary>The creation date of a domain (StatusDomain).</summary>
    public const string CreatedDate = "CREATED_DATE";

    /// <summary>The expiry date of a domain (StatusDomain).</summary>
    public const string ExpirationDate = "REGISTRATION_EXPIRATION_DATE";

    /// <summary>The transfer lock of a domain, 1 or 0 (StatusDomain).</summary>
    public const string TransferLock = "TRANSFER_LOCK";

    /// <summary>The renewal mode of a domain (StatusDomain).</summary>
    public const string RenewalMode = "RENEWALMODE";

    /// <summary>The authorization code of a domain (StatusDomain, SetAuthCode).</summary>
    public const string Auth = "AUTH";

    /// <summary>The nameservers of a domain (StatusDomain).</summary>
    public const string Nameserver = "NAMESERVER";

    /// <summary>The registrant handle of a domain (StatusDomain).</summary>
    public const string OwnerContact = "OWNER_CONTACT";

    /// <summary>The handle of a contact (AddContact, StatusContact).</summary>
    public const string Contact = "CONTACT";

    /// <summary>The first name of a contact (StatusContact).</summary>
    public const string FirstName = "FIRST_NAME";

    /// <summary>The last name of a contact (StatusContact).</summary>
    public const string LastName = "LAST_NAME";

    /// <summary>The organization of a contact (StatusContact).</summary>
    public const string Organization = "ORGANIZATION";

    /// <summary>The street lines of a contact (StatusContact).</summary>
    public const string Street = "STREET";

    /// <summary>The city of a contact (StatusContact).</summary>
    public const string City = "CITY";

    /// <summary>The state of a contact (StatusContact).</summary>
    public const string State = "STATE";

    /// <summary>The postal code of a contact (StatusContact).</summary>
    public const string Zip = "ZIP";

    /// <summary>The country of a contact (StatusContact).</summary>
    public const string Country = "COUNTRY";

    /// <summary>The phone of a contact (StatusContact).</summary>
    public const string Phone = "PHONE";

    /// <summary>The e-mail address of a contact (StatusContact).</summary>
    public const string Email = "EMAIL";

    /// <summary>The fee class of a name, Premium or Standard (CheckDomain).</summary>
    public const string FeeClass = "X-FEE-CLASS";

    /// <summary>The fee amount of a name (CheckDomain).</summary>
    public const string FeeAmount = "X-FEE-AMOUNT";

    /// <summary>The fee currency of a name (CheckDomain).</summary>
    public const string FeeCurrency = "X-FEE-CURRENCY";

    /// <summary>The fee class word of a premium name.</summary>
    public const string PremiumClass = "Premium";

    /// <summary>The total rows of a list (QueryDomainList).</summary>
    public const string Total = "TOTAL";

    /// <summary>The zone of a price row (QueryZoneList).</summary>
    public const string Zone = "ZONE";

    /// <summary>The setup fee of a zone (QueryZoneList).</summary>
    public const string Setup = "SETUP";

    /// <summary>The annual fee of a zone (QueryZoneList).</summary>
    public const string Annual = "ANNUAL";

    /// <summary>The transfer fee of a zone (QueryZoneList).</summary>
    public const string Transfer = "TRANSFER";

    /// <summary>The currency of a zone (QueryZoneList).</summary>
    public const string Currency = "CURRENCY";

    /// <summary>Whether the zone is active for the account, 1 or 0 (QueryZoneList).</summary>
    public const string Active = "ACTIVE";

    /// <summary>The record lines of a zone (QueryDNSZoneRRList).</summary>
    public const string ResourceRecord = "RR";

    /// <summary>The forwarded address of a mail forwarding (QueryMailFwdList).</summary>
    public const string From = "FROM";

    /// <summary>The comma separated destinations of a mail forwarding (QueryMailFwdList).</summary>
    public const string To = "TO";
}
