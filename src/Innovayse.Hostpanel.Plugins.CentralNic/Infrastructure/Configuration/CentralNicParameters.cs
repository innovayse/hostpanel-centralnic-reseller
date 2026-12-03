namespace Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure.Configuration;

/// <summary>The documented request parameter names and fixed values the plugin sends.</summary>
internal static class CentralNicParameters
{
    /// <summary>The login of the account.</summary>
    public const string Login = "s_login";

    /// <summary>The password of the account. Never logged.</summary>
    public const string Password = "s_pw";

    /// <summary>The operation mode; <c>OTE</c> runs the command on the test system.</summary>
    public const string OperationMode = "s_opmode";

    /// <summary>The command name.</summary>
    public const string Command = "command";

    /// <summary>The domain name.</summary>
    public const string Domain = "domain";

    /// <summary>The period in years.</summary>
    public const string Period = "period";

    /// <summary>The current expiry year of a renewal.</summary>
    public const string Expiration = "expiration";

    /// <summary>The authorization code of a transfer.</summary>
    public const string Auth = "auth";

    /// <summary>The action of TransferDomain or SetAuthCode.</summary>
    public const string Action = "action";

    /// <summary>The TransferDomain action that requests a transfer in.</summary>
    public const string ActionRequest = "REQUEST";

    /// <summary>The TransferDomain action that cancels a pending transfer in.</summary>
    public const string ActionCancel = "CANCEL";

    /// <summary>The SetAuthCode action that sets a code.</summary>
    public const string ActionSet = "SET";

    /// <summary>The transfer lock flag, 1 or 0.</summary>
    public const string TransferLock = "transferlock";

    /// <summary>The renewal mode.</summary>
    public const string RenewalMode = "renewalmode";

    /// <summary>A contact handle.</summary>
    public const string Contact = "contact";

    /// <summary>The prefix of the numbered nameserver parameters.</summary>
    public const string NameserverPrefix = "nameserver";

    /// <summary>The registrant handle.</summary>
    public const string OwnerContact = "ownercontact0";

    /// <summary>The administrative contact handle.</summary>
    public const string AdminContact = "admincontact0";

    /// <summary>The technical contact handle.</summary>
    public const string TechContact = "techcontact0";

    /// <summary>The billing contact handle.</summary>
    public const string BillingContact = "billingcontact0";

    /// <summary>The DNS zone name.</summary>
    public const string DnsZone = "dnszone";

    /// <summary>The prefix of the record lines of a new zone.</summary>
    public const string RecordPrefix = "rr";

    /// <summary>The prefix of the record lines to add to a zone.</summary>
    public const string AddRecordPrefix = "addrr";

    /// <summary>The prefix of the record lines to remove from a zone.</summary>
    public const string DeleteRecordPrefix = "delrr";

    /// <summary>The forwarded address of a mail forwarding.</summary>
    public const string From = "from";

    /// <summary>The destination of a mail forwarding.</summary>
    public const string To = "to";

    /// <summary>Asks a list for one column per property.</summary>
    public const string Wide = "wide";

    /// <summary>The most rows a list answers.</summary>
    public const string Limit = "limit";

    /// <summary>The value of a flag that is on.</summary>
    public const string On = "1";

    /// <summary>The value of a flag that is off.</summary>
    public const string Off = "0";

    /// <summary>The first name of a contact.</summary>
    public const string FirstName = "firstname";

    /// <summary>The last name of a contact.</summary>
    public const string LastName = "lastname";

    /// <summary>The organization of a contact.</summary>
    public const string Organization = "organization";

    /// <summary>The first street line of a contact.</summary>
    public const string Street0 = "street0";

    /// <summary>The second street line of a contact.</summary>
    public const string Street1 = "street1";

    /// <summary>The city of a contact.</summary>
    public const string City = "city";

    /// <summary>The state or province of a contact.</summary>
    public const string State = "state";

    /// <summary>The postal code of a contact.</summary>
    public const string Zip = "zip";

    /// <summary>The two-letter country code of a contact.</summary>
    public const string Country = "country";

    /// <summary>The phone number of a contact.</summary>
    public const string Phone = "phone";

    /// <summary>The fax number of a contact.</summary>
    public const string Fax = "fax";

    /// <summary>The e-mail address of a contact.</summary>
    public const string Email = "email";
}
