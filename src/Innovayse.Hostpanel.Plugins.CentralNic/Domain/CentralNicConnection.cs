using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>The CentralNic Reseller account a call runs against, checked and ready to use.</summary>
/// <param name="Login">
/// The API login (<c>s_login</c>), or <c>account:user</c> for a sub-user. Sent in the body only.
/// </param>
/// <param name="Password">The API password (<c>s_pw</c>). Sent in the body only, never logged or printed.</param>
/// <param name="Environment">The system the test mode asked for.</param>
/// <param name="BaseUri">The address of the API of that system, with an empty path.</param>
internal sealed record CentralNicConnection(
    string Login,
    string Password,
    CentralNicEnvironment Environment,
    Uri BaseUri)
{
    /// <summary>
    /// Builds the connection from what the host saved. A connection that cannot be used is refused here, so no call is
    /// sent with half an account or to the wrong system.
    /// </summary>
    /// <param name="connection">The account as the host hands it over: the login as the account name, the password
    /// as the API key.</param>
    /// <returns>
    /// The connection, or null when the login or the password is missing, too long or holds a control character, when
    /// the login holds a white space, or when a saved address is not the API of the system the test mode asks for.
    /// </returns>
    public static CentralNicConnection? TryCreate(RegistrarConnection connection)
    {
        var login = connection.AccountName?.Trim();
        var password = connection.ApiKey;
        if (login is null
            || password is null
            || !IsCredential(login)
            || !IsCredential(password)
            || login.Any(char.IsWhiteSpace))
        {
            return null;
        }

        var environment = connection.TestMode ? CentralNicEnvironment.Ote : CentralNicEnvironment.Live;
        var baseUri = ResolveBase(connection.ApiUrl, environment);
        return baseUri is null ? null : new CentralNicConnection(login, password, environment, baseUri);
    }

    /// <summary>Tells whether a text can be a login or a password.</summary>
    /// <param name="text">The text.</param>
    /// <returns>True for 1 to 256 characters, none of them a control character.</returns>
    private static bool IsCredential(string text)
    {
        return text.Length is >= 1 and <= CentralNicLimits.MaxCredentialLength && !text.Any(char.IsControl);
    }

    /// <summary>
    /// Picks the API address. Only the host of the system is accepted, so a test mode that is on can never reach the
    /// live API and a test mode that is off can never reach the test API, whatever address was saved.
    /// </summary>
    /// <param name="apiUrl">The saved address, or null for the system's own.</param>
    /// <param name="environment">The system.</param>
    /// <returns>The address, or null when the saved one is anything but the plain https address of that host.</returns>
    private static Uri? ResolveBase(string? apiUrl, CentralNicEnvironment environment)
    {
        var host = CentralNicEndpoints.HostOf(environment);
        var expected = new Uri(Uri.UriSchemeHttps + Uri.SchemeDelimiter + host + "/");
        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            return expected;
        }

        var accepted = Uri.TryCreate(apiUrl.Trim(), UriKind.Absolute, out var saved)
            && saved.Scheme == Uri.UriSchemeHttps
            && saved.IsDefaultPort
            && saved.UserInfo.Length == 0
            && saved.AbsolutePath == "/"
            && saved.Query.Length == 0
            && saved.Fragment.Length == 0
            && string.Equals(saved.Host, host, StringComparison.OrdinalIgnoreCase);
        return accepted ? expected : null;
    }

    /// <summary>Prints the record without its secret members, so the generated ToString never reveals them.</summary>
    /// <param name="builder">The builder the generated ToString is assembling.</param>
    /// <returns>Always true: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Login = ").Append(SecretMask.Text);
        builder.Append(", Password = ").Append(SecretMask.Text);
        builder.Append(", Environment = ").Append(Environment);
        builder.Append(", BaseUri = ").Append(BaseUri);
        return true;
    }
}
