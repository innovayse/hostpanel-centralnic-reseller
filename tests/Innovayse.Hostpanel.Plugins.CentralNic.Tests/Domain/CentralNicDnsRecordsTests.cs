using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Domain;

/// <summary>The resource record lines of the KeyDNS commands, written and read.</summary>
public sealed class CentralNicDnsRecordsTests
{
    /// <summary>The zone the lines belong to.</summary>
    private const string Zone = "example.com";

    /// <summary>A record is written as <c>name TTL IN TYPE rdata</c>, with the priority first for MX.</summary>
    [Fact]
    public void Format_WritesTheDocumentedLine()
    {
        var a = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", 3600, null);
        var mx = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.com.", 28800, 10);
        var txt = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Txt, "@", "v=spf1 -all", 300, null);

        Assert.Equal("@ 3600 IN A 192.0.2.1", CentralNicDnsRecords.Format(a));
        Assert.Equal("@ 28800 IN MX 10 mail.example.com.", CentralNicDnsRecords.Format(mx));
        Assert.Equal("@ 300 IN TXT \"v=spf1 -all\"", CentralNicDnsRecords.Format(txt));
    }

    /// <summary>
    /// An MX without a priority, an A with one, a negative TTL or a value with a line break is not written.
    /// </summary>
    [Fact]
    public void Format_RecordThatDoesNotFit_ReturnsNull()
    {
        Assert.Null(CentralNicDnsRecords.Format(
            new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.com.", 300, null)));
        Assert.Null(CentralNicDnsRecords.Format(
            new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", 300, 5)));
        Assert.Null(CentralNicDnsRecords.Format(
            new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "@", "192.0.2.1", -1, null)));
        Assert.Null(CentralNicDnsRecords.Format(
            new RegistrarDnsRecord(null, RegistrarDnsRecordType.Txt, "@", "a\nb", 300, null)));
    }

    /// <summary>
    /// The documentation examples are read back, with absolute owner names made relative to the zone.
    /// </summary>
    [Fact]
    public void Parse_DocumentationExamples_AreRead()
    {
        var a = CentralNicDnsRecords.Parse("test.example.com. 28800 IN A 192.0.2.1", Zone);
        var mx = CentralNicDnsRecords.Parse("example.com. 28800 IN MX 10 mail.example.com.", Zone);
        var txt = CentralNicDnsRecords.Parse("@ IN TXT \"v=spf1 ip4:192.0.2.0/24 -all\"", Zone);
        var caa = CentralNicDnsRecords.Parse("@ IN CAA 0 issue digicert.com", Zone);

        Assert.Equal(
            new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "test", "192.0.2.1", 28800, null),
            a?.Record);
        Assert.Equal(
            new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.com.", 28800, 10),
            mx?.Record);
        Assert.Equal("v=spf1 ip4:192.0.2.0/24 -all", txt?.Record.Value);
        Assert.Equal("0 issue digicert.com", caa?.Record.Value);
    }

    /// <summary>A type the host does not manage, such as SOA, is skipped.</summary>
    [Fact]
    public void Parse_UnmanagedType_ReturnsNull()
    {
        Assert.Null(CentralNicDnsRecords.Parse(
            "@ 3600 IN SOA ns1.example.net. hostmaster.example.com. 1 3600 900 604800 3600",
            Zone));
    }

    /// <summary>
    /// Records match on type, host, value and priority, a host without regard to case and a trailing dot.
    /// </summary>
    [Fact]
    public void SameRecord_ComparesTheIdentityOfARecord()
    {
        var left = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Cname, "WWW", "example.com.", 300, null);
        var right = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Cname, "www", "example.com", 3600, null);
        var other = right with { Value = "example.net" };

        Assert.True(CentralNicDnsRecords.SameRecord(left, right));
        Assert.False(CentralNicDnsRecords.SameRecordAndTtl(left, right));
        Assert.False(CentralNicDnsRecords.SameRecord(left, other));
    }
}
