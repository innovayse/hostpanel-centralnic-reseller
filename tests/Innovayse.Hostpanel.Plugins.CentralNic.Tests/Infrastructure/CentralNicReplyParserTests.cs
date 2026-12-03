using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Infrastructure;

/// <summary>The reader of the plain text reply block.</summary>
public sealed class CentralNicReplyParserTests
{
    /// <summary>
    /// The QueryDomainList block of the documentation shape is read: the code, and the properties by name without
    /// regard to case and by index; the description, the timings and the frame lines are ignored.
    /// </summary>
    [Fact]
    public void Parse_DocumentedBlock_ReadsTheCodeAndTheProperties()
    {
        const string body = "[RESPONSE]\r\n"
            + "code = 200\r\n"
            + "description = Command completed successfully\r\n"
            + "queuetime = 0\r\n"
            + "runtime = 0.034\r\n"
            + "property[column][0] = domain\r\n"
            + "property[domain][0] = example.com\r\n"
            + "property[domain][1] = example.net\r\n"
            + "property[count][0] = 2\r\n"
            + "property[total][0] = 2\r\n"
            + "EOF\r\n";

        var reply = CentralNicReplyParser.Parse(body);

        Assert.NotNull(reply);
        Assert.Equal(200, reply.Code);
        Assert.Equal(new[] { "example.com", "example.net" }, reply.All("DOMAIN"));
        Assert.Equal("2", reply.First("TOTAL"));
        Assert.Null(reply.First("description"));
    }

    /// <summary>A value with an equals sign keeps everything after the first one.</summary>
    [Fact]
    public void Parse_ValueWithEqualsSign_KeepsTheWholeValue()
    {
        var reply = CentralNicReplyParser.Parse("code = 200\nproperty[RR][0] = @ IN TXT \"a=b\"\n");

        Assert.Equal("@ IN TXT \"a=b\"", reply?.First("RR"));
    }

    /// <summary>A body without a readable code is no reply.</summary>
    /// <param name="body">The body.</param>
    [Theory]
    [InlineData("")]
    [InlineData("<html>error</html>")]
    [InlineData("code = abc\n")]
    public void Parse_NoCode_ReturnsNull(string body)
    {
        Assert.Null(CentralNicReplyParser.Parse(body));
    }

    /// <summary>The printed reply shows the code and not the properties, which can carry personal data.</summary>
    [Fact]
    public void ToString_HidesTheProperties()
    {
        var reply = CentralNicReplyParser.Parse("code = 200\nproperty[AUTH][0] = Secret-Auth-1\n");

        Assert.DoesNotContain("Secret-Auth-1", reply?.ToString() ?? string.Empty, StringComparison.Ordinal);
    }
}
