using Innovayse.Hostpanel.Plugins.CentralNic.Domain;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Domain;

/// <summary>The checks and the normal form of a domain name.</summary>
public sealed class CentralNicDomainNameTests
{
    /// <summary>A valid name is trimmed, lower cased, freed of its trailing dot and put in ASCII.</summary>
    /// <param name="input">The name as passed.</param>
    /// <param name="expected">The normal form.</param>
    [Theory]
    [InlineData(" Example.COM. ", "example.com")]
    [InlineData("shop.example.co.uk", "shop.example.co.uk")]
    [InlineData("bücher.example", "xn--bcher-kva.example")]
    public void Normalize_ValidName_ReturnsTheNormalForm(string input, string expected)
    {
        Assert.Equal(expected, CentralNicDomainName.Normalize(input));
    }

    /// <summary>A name without a dot, with an empty or hyphen-edged label, or with a space is refused.</summary>
    /// <param name="input">The name as passed.</param>
    [Theory]
    [InlineData("")]
    [InlineData("localhost")]
    [InlineData("a..example")]
    [InlineData("-a.example")]
    [InlineData("a b.example")]
    [InlineData("a_b.example")]
    public void Normalize_InvalidName_ReturnsNull(string input)
    {
        Assert.Null(CentralNicDomainName.Normalize(input));
    }

    /// <summary>The zone of a name is everything after its first label.</summary>
    [Fact]
    public void ZoneOf_ReturnsThePartAfterTheFirstLabel()
    {
        Assert.Equal("co.uk", CentralNicDomainName.ZoneOf("example.co.uk"));
    }
}
