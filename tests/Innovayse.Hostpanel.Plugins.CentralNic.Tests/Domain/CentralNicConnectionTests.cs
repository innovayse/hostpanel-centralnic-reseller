using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Domain;

/// <summary>The checked connection: the system the test mode picks, refused credentials, and nothing printed.</summary>
public sealed class CentralNicConnectionTests
{
    /// <summary>With the test mode off the live host is used; with it on, the OT&amp;E host.</summary>
    /// <param name="testMode">The test mode.</param>
    /// <param name="host">The expected host.</param>
    /// <param name="environment">The expected system.</param>
    [Theory]
    [InlineData(false, "api.rrpproxy.net", CentralNicEnvironment.Live)]
    [InlineData(true, "api-ote.rrpproxy.net", CentralNicEnvironment.Ote)]
    public void TryCreate_PicksTheHostOfTheTestMode(bool testMode, string host, CentralNicEnvironment environment)
    {
        var connection = CentralNicConnection.TryCreate(
            new RegistrarConnection("login", "secret", null, null, testMode));

        Assert.NotNull(connection);
        Assert.Equal(host, connection.BaseUri.Host);
        Assert.Equal(environment, connection.Environment);
    }

    /// <summary>A missing, empty or control-character credential, or a login with a space, is refused.</summary>
    /// <param name="login">The login.</param>
    /// <param name="password">The password.</param>
    [Theory]
    [InlineData(null, "secret")]
    [InlineData("login", null)]
    [InlineData("   ", "secret")]
    [InlineData("log in", "secret")]
    [InlineData("login", "sec\nret")]
    [InlineData("login", "")]
    public void TryCreate_UnusableCredential_IsRefused(string? login, string? password)
    {
        Assert.Null(CentralNicConnection.TryCreate(new RegistrarConnection(login, password, null, null, false)));
    }

    /// <summary>
    /// A saved address of the other system, or any other address, is refused, so the systems never mix.
    /// </summary>
    /// <param name="apiUrl">The saved address.</param>
    /// <param name="testMode">The test mode.</param>
    [Theory]
    [InlineData("https://api-ote.rrpproxy.net/", false)]
    [InlineData("https://api.rrpproxy.net/", true)]
    [InlineData("http://api.rrpproxy.net/", false)]
    [InlineData("https://api.rrpproxy.net:8443/", false)]
    [InlineData("https://203.0.113.10/", false)]
    public void TryCreate_AddressOfAnotherSystem_IsRefused(string apiUrl, bool testMode)
    {
        Assert.Null(CentralNicConnection.TryCreate(new RegistrarConnection("login", "secret", apiUrl, null, testMode)));
    }

    /// <summary>A sub-user login in the documented account:user form is accepted.</summary>
    [Fact]
    public void TryCreate_SubUserLogin_IsAccepted()
    {
        var connection = new RegistrarConnection("acct:user", "secret", null, null, false);

        Assert.NotNull(CentralNicConnection.TryCreate(connection));
    }

    /// <summary>The printed connection shows neither the login nor the password.</summary>
    [Fact]
    public void ToString_HidesTheCredentials()
    {
        var connection = CentralNicConnection.TryCreate(
            new RegistrarConnection("login-0001", "secret-0001", null, null, false));

        var printed = connection?.ToString() ?? string.Empty;

        Assert.DoesNotContain("login-0001", printed, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-0001", printed, StringComparison.Ordinal);
    }
}
