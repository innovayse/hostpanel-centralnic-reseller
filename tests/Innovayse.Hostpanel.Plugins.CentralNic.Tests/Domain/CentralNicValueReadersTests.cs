using Innovayse.Hostpanel.Plugins.CentralNic.Domain;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Domain;

/// <summary>The readers of dates, amounts, mail addresses and nameserver lists.</summary>
public sealed class CentralNicValueReadersTests
{
    /// <summary>The documented ISO form and the space-separated forms are read as UTC.</summary>
    /// <param name="text">The property value.</param>
    [Theory]
    [InlineData("2027-03-01T10:00:00")]
    [InlineData("2027-03-01 10:00:00")]
    [InlineData("2027-03-01 10:00:00.0")]
    public void Dates_Parse_ReadsTheAcceptedForms(string text)
    {
        Assert.Equal(new DateTimeOffset(2027, 3, 1, 10, 0, 0, TimeSpan.Zero), CentralNicDates.Parse(text));
    }

    /// <summary>A text in no accepted form, or none, is no date.</summary>
    /// <param name="text">The property value.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("01.03.2027")]
    [InlineData("soon")]
    public void Dates_Parse_OtherText_ReturnsNull(string? text)
    {
        Assert.Null(CentralNicDates.Parse(text));
    }

    /// <summary>An amount is read exactly; a negative or malformed one is not.</summary>
    [Fact]
    public void Money_Parse_ReadsExactAmounts()
    {
        Assert.Equal(11.25m, CentralNicMoney.Parse("11.25"));
        Assert.Null(CentralNicMoney.Parse("-1.00"));
        Assert.Null(CentralNicMoney.Parse("1,00"));
        Assert.True(CentralNicMoney.IsCurrency("USD"));
        Assert.False(CentralNicMoney.IsCurrency("usd"));
    }

    /// <summary>A mailbox name is completed with the domain; an address on another domain is refused.</summary>
    [Fact]
    public void MailAddresses_SourceOf_CompletesAndChecksTheSource()
    {
        Assert.Equal("info@example.com", CentralNicMailAddresses.SourceOf("Info", "example.com"));
        Assert.Equal("info@example.com", CentralNicMailAddresses.SourceOf("info@example.com", "example.com"));
        Assert.Null(CentralNicMailAddresses.SourceOf("info@example.net", "example.com"));
        Assert.Null(CentralNicMailAddresses.SourceOf("in fo", "example.com"));
    }

    /// <summary>A destination is one address; a list or a name without a domain is refused.</summary>
    [Fact]
    public void MailAddresses_DestinationOf_AcceptsOneAddressOnly()
    {
        Assert.Equal("ada@example.org", CentralNicMailAddresses.DestinationOf(" ada@example.org "));
        Assert.Null(CentralNicMailAddresses.DestinationOf("ada@example.org,bob@example.org"));
        Assert.Null(CentralNicMailAddresses.DestinationOf("ada"));
    }

    /// <summary>Nameservers are normalized and deduplicated; a list in another order is the same set.</summary>
    [Fact]
    public void Nameservers_NormalizeAndCompare()
    {
        var list = CentralNicNameservers.Normalize(["NS1.example.net.", "ns2.example.net", "ns1.example.net"]);

        Assert.Equal(new[] { "ns1.example.net", "ns2.example.net" }, list);
        Assert.True(CentralNicNameservers.SameSet(["ns2.example.net", "ns1.example.net"], list ?? []));
        Assert.Null(CentralNicNameservers.Normalize(["not a host"]));
    }
}
