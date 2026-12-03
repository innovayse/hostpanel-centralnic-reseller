using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application.Interfaces;

/// <summary>
/// The commands the plugin sends to CentralNic Reseller, one method each. A method answers the value or a definite
/// refusal; it throws <see cref="CentralNicUnavailableException"/> when the result is not known and
/// <see cref="CentralNicUnexpectedReplyException"/> when the answer is not understood. Every name passed in is already
/// normalized.
/// </summary>
internal interface ICentralNicApi
{
    /// <summary>Checks whether a name can be registered (CheckDomain).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The availability, or a refusal.</returns>
    Task<CentralNicResult<CentralNicAvailability>> CheckDomainAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct);

    /// <summary>Reads a domain the account holds (StatusDomain).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The domain, or <c>NotFound</c> when the account does not hold it.</returns>
    Task<CentralNicResult<CentralNicDomainInfo>> StatusDomainAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct);

    /// <summary>Tells whether an incoming transfer of a domain is pending (StatusDomainTransfer).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done when one is pending, <c>NotFound</c> when none is.</returns>
    Task<CentralNicResult> StatusDomainTransferAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct);

    /// <summary>Creates a contact handle (AddContact).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="contact">The contact. Personal data.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The handle, or a refusal.</returns>
    Task<CentralNicResult<string>> AddContactAsync(
        CentralNicConnection connection,
        RegistrarContact contact,
        CancellationToken ct);

    /// <summary>Reads a contact handle (StatusContact).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="handle">The handle.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The contact, or a refusal.</returns>
    Task<CentralNicResult<RegistrarContact>> StatusContactAsync(
        CentralNicConnection connection,
        string handle,
        CancellationToken ct);

    /// <summary>Registers a domain (AddDomain).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="registration">The registration.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> AddDomainAsync(
        CentralNicConnection connection,
        CentralNicRegistration registration,
        CancellationToken ct);

    /// <summary>Requests an incoming transfer (TransferDomain, <c>action=REQUEST</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="order">The transfer.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> RequestTransferAsync(
        CentralNicConnection connection,
        CentralNicTransferOrder order,
        CancellationToken ct);

    /// <summary>Cancels a pending incoming transfer (TransferDomain, <c>action=CANCEL</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> CancelTransferAsync(CentralNicConnection connection, string domain, CancellationToken ct);

    /// <summary>Renews a domain (RenewDomain), guarded by its current expiry year.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="years">The period in years.</param>
    /// <param name="expirationYear">The current expiry year (<c>expiration</c>); the API refuses a renewal whose year
    /// does not match, so a repeat cannot renew twice.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> RenewDomainAsync(
        CentralNicConnection connection,
        string domain,
        int years,
        int expirationYear,
        CancellationToken ct);

    /// <summary>
    /// Replaces the nameservers of a domain (ModifyDomain, <c>nameserver0</c> to <c>nameserver12</c>).
    /// </summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="nameservers">The normalized nameservers.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> SetNameserversAsync(
        CentralNicConnection connection,
        string domain,
        IReadOnlyList<string> nameservers,
        CancellationToken ct);

    /// <summary>Sets the transfer lock of a domain (ModifyDomain, <c>transferlock</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="locked">Whether the domain is locked.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> SetTransferLockAsync(
        CentralNicConnection connection,
        string domain,
        bool locked,
        CancellationToken ct);

    /// <summary>Sets the contacts of the four roles of a domain (ModifyDomain).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="contacts">The handles.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> SetContactsAsync(
        CentralNicConnection connection,
        string domain,
        CentralNicRoleHandles contacts,
        CancellationToken ct);

    /// <summary>Sets a new authorization code (SetAuthCode) and answers it.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The code the API answered in <c>AUTH</c>, or a refusal.</returns>
    Task<CentralNicResult<string>> SetAuthCodeAsync(
        CentralNicConnection connection,
        string domain,
        CancellationToken ct);

    /// <summary>Sets the renewal mode of a domain (SetDomainRenewalMode).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The name.</param>
    /// <param name="mode">One of <see cref="CentralNicRenewalModes"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> SetRenewalModeAsync(
        CentralNicConnection connection,
        string domain,
        string mode,
        CancellationToken ct);

    /// <summary>Counts the domains of the account (QueryDomainList with one row); used to test the login.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The <c>TOTAL</c>, or a refusal.</returns>
    Task<CentralNicResult<CentralNicDomainCount>> CountDomainsAsync(
        CentralNicConnection connection,
        CancellationToken ct);

    /// <summary>Lists the active zones of the account with their fees (QueryZoneList).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The rows that are active and complete, or a refusal.</returns>
    Task<CentralNicResult<IReadOnlyList<CentralNicZonePrice>>> QueryZonePricesAsync(
        CentralNicConnection connection,
        CancellationToken ct);

    /// <summary>Tells whether a DNS zone exists (StatusDNSZone).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="zone">The zone name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done when it exists, <c>NotFound</c> when it does not.</returns>
    Task<CentralNicResult> StatusDnsZoneAsync(CentralNicConnection connection, string zone, CancellationToken ct);

    /// <summary>Lists the records of a DNS zone (QueryDNSZoneRRList).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="zone">The zone name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records of the types the host manages, or <c>NotFound</c> when there is no zone.</returns>
    Task<CentralNicResult<IReadOnlyList<CentralNicZoneRecord>>> QueryDnsRecordsAsync(
        CentralNicConnection connection,
        string zone,
        CancellationToken ct);

    /// <summary>Creates a DNS zone (AddDNSZone), with the records given.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="zone">The zone name.</param>
    /// <param name="lines">The record lines (<c>rr0</c> and on); empty for an empty zone.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> AddDnsZoneAsync(
        CentralNicConnection connection,
        string zone,
        IReadOnlyList<string> lines,
        CancellationToken ct);

    /// <summary>Adds and removes records of a DNS zone in one command (ModifyDNSZone).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="zone">The zone name.</param>
    /// <param name="add">The lines to add (<c>addrr0</c> and on).</param>
    /// <param name="remove">The lines to remove (<c>delrr0</c> and on), as the API wrote them.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> ModifyDnsZoneAsync(
        CentralNicConnection connection,
        string zone,
        IReadOnlyList<string> add,
        IReadOnlyList<string> remove,
        CancellationToken ct);

    /// <summary>Deletes a DNS zone and all its records (DeleteDNSZone).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="zone">The zone name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> DeleteDnsZoneAsync(CentralNicConnection connection, string zone, CancellationToken ct);

    /// <summary>Lists the e-mail forwardings of a zone (QueryMailFwdList with <c>WIDE=1</c>).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="zone">The zone name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The forwardings, or a refusal.</returns>
    Task<CentralNicResult<IReadOnlyList<CentralNicMailForward>>> QueryMailForwardsAsync(
        CentralNicConnection connection,
        string zone,
        CancellationToken ct);

    /// <summary>Adds an e-mail forwarding (AddMailFwd).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="from">The full source address.</param>
    /// <param name="to">The destination address.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> AddMailForwardAsync(
        CentralNicConnection connection,
        string from,
        string to,
        CancellationToken ct);

    /// <summary>Deletes the e-mail forwarding of a source address (DeleteMailFwd).</summary>
    /// <param name="connection">The account.</param>
    /// <param name="from">The full source address.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    Task<CentralNicResult> DeleteMailForwardAsync(CentralNicConnection connection, string from, CancellationToken ct);
}
