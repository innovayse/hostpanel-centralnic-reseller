using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>A domain the account holds, as StatusDomain answers it.</summary>
/// <param name="Name">The domain name, in ASCII and lower case.</param>
/// <param name="Statuses">The words of the <c>STATUS</c> property, as written.</param>
/// <param name="CreatedAt">The <c>CREATED_DATE</c>, or null when missing or unreadable.</param>
/// <param name="ExpiresAt">The <c>REGISTRATION_EXPIRATION_DATE</c>, or null when missing or unreadable.</param>
/// <param name="TransferLocked">The <c>TRANSFER_LOCK</c> (1 or 0), or null when the zone has no transfer lock.</param>
/// <param name="RenewalMode">The <c>RENEWALMODE</c> word, or null when missing.</param>
/// <param name="AuthCode">The <c>AUTH</c> code, or null when none is set. A secret: never printed.</param>
/// <param name="Nameservers">The <c>NAMESERVER</c> host names, in lower case and without a trailing dot.</param>
/// <param name="OwnerContact">The <c>OWNER_CONTACT</c> handle, or null when missing.</param>
internal sealed record CentralNicDomainInfo(
    string Name,
    IReadOnlyList<string> Statuses,
    DateTimeOffset? CreatedAt,
    DateTimeOffset? ExpiresAt,
    bool? TransferLocked,
    string? RenewalMode,
    string? AuthCode,
    IReadOnlyList<string> Nameservers,
    string? OwnerContact)
{
    /// <summary>The status word of a domain that is registered and in use.</summary>
    public const string ActiveStatus = "ACTIVE";

    /// <summary>Gets a value that says whether the domain is active, so an order on it is complete.</summary>
    public bool IsActive => Statuses.Contains(ActiveStatus, StringComparer.Ordinal);

    /// <summary>Prints the record without its authorization code.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Name = ").Append(Name);
        builder.Append(", Statuses = ").Append(string.Join(' ', Statuses));
        builder.Append(", ExpiresAt = ").Append(ExpiresAt);
        builder.Append(", TransferLocked = ").Append(TransferLocked);
        builder.Append(", RenewalMode = ").Append(RenewalMode);
        builder.Append(", AuthCode = ").Append(AuthCode is null ? "none" : SecretMask.Text);
        return true;
    }
}
