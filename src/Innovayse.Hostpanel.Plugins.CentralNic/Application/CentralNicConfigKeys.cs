namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>The setting keys of <c>plugin.json</c>, read only for the status check, which has no connection.</summary>
internal static class CentralNicConfigKeys
{
    /// <summary>The API login, a secret setting.</summary>
    public const string Login = "api_login";

    /// <summary>The API password, a secret setting.</summary>
    public const string Password = "api_password";

    /// <summary>The OT&amp;E switch, a boolean setting.</summary>
    public const string TestMode = "test_mode";

    /// <summary>The value of the OT&amp;E switch when none was saved: off.</summary>
    public const bool TestModeDefault = false;
}
