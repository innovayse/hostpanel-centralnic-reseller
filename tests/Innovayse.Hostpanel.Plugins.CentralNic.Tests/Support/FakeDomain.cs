namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

/// <summary>A domain the fake API holds for the account; a test changes it freely.</summary>
internal sealed class FakeDomain
{
    /// <summary>Gets or sets the status word.</summary>
    public string Status { get; set; } = "ACTIVE";

    /// <summary>Gets or sets the expiry.</summary>
    public DateTimeOffset ExpiresAt { get; set; } = new(2027, 3, 1, 10, 0, 0, TimeSpan.Zero);

    /// <summary>Gets or sets the transfer lock, 1 or 0.</summary>
    public string TransferLock { get; set; } = "1";

    /// <summary>Gets or sets the renewal mode.</summary>
    public string RenewalMode { get; set; } = "DEFAULT";

    /// <summary>Gets or sets the authorization code, or an empty text for none. Made up.</summary>
    public string AuthCode { get; set; } = "Auth-Code-0001";

    /// <summary>Gets the nameservers.</summary>
    public List<string> Nameservers { get; } = ["ns1.example.net", "ns2.example.net"];

    /// <summary>Gets or sets the registrant handle.</summary>
    public string OwnerContact { get; set; } = "P-ABC1";

    /// <summary>Gets or sets the administrative handle.</summary>
    public string AdminContact { get; set; } = "P-ABC1";
}
