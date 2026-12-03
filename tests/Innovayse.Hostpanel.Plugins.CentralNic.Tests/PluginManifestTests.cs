using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.CentralNic.Application;
using Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests;

/// <summary>The shipped <c>plugin.json</c>: it must read as the SDK's manifest and agree with the code.</summary>
public sealed class PluginManifestTests
{
    /// <summary>The locales the manifest must translate every text into.</summary>
    private static readonly string[] Locales = ["en", "ru", "hy"];

    /// <summary>
    /// Reads the manifest the way the SDK types describe it: camelCase names, enum names in any case.
    /// </summary>
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Loads the manifest as it is written in the repository.</summary>
    /// <returns>The manifest.</returns>
    private static PluginManifest Load()
    {
        var text = RepositoryFiles.ReadText(RepositoryFiles.ProjectFolder + "/plugin.json");
        return JsonSerializer.Deserialize<PluginManifest>(text, Options)
            ?? throw new InvalidOperationException("The manifest is empty.");
    }

    /// <summary>Lists the texts a manifest points at: every label and every description.</summary>
    /// <param name="manifest">The manifest.</param>
    /// <returns>The keys the locales must define.</returns>
    private static List<string> ReferencedKeys(PluginManifest manifest)
    {
        return manifest.GetSettings()
            .SelectMany(setting => new[] { setting.Label, setting.Description })
            .OfType<string>()
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// The manifest declares version 2, a registrar plugin owned by Innovayse, and the id the plugin names.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresAV2RegistrarPluginOwnedByInnovayse()
    {
        var manifest = Load();

        Assert.Equal(2, manifest.ManifestVersion);
        Assert.Equal(PluginType.Registrar, manifest.Type);
        Assert.Equal(CentralNicRegistrarPlugin.PluginId, manifest.Id);
        Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*$", manifest.Id);
        Assert.Equal("Innovayse", manifest.Author);
        Assert.Equal("1.0", manifest.SdkVersion);
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>
    /// The manifest promises the operations, the DNS switch and e-mail forwarding, and nothing else, and the class
    /// implements exactly that: no WHOIS lookup, which the API does not have.
    /// </summary>
    [Fact]
    public void Manifest_PromisesOnlyWhatThePluginImplements()
    {
        var manifest = Load();
        var plugin = typeof(CentralNicRegistrarPlugin);

        Assert.Equal(
            new[]
            {
                PluginCapabilities.RegistrarOperations,
                PluginCapabilities.RegistrarDnsManagement,
                PluginCapabilities.RegistrarEmailForwarding,
            },
            manifest.Capabilities.ToArray());
        Assert.True(typeof(IRegistrarOperationsPlugin).IsAssignableFrom(plugin));
        Assert.True(typeof(IRegistrarDnsManagementPlugin).IsAssignableFrom(plugin));
        Assert.True(typeof(IRegistrarEmailForwardingPlugin).IsAssignableFrom(plugin));
        Assert.False(typeof(IRegistrarWhoisPlugin).IsAssignableFrom(plugin));
        Assert.False(typeof(IRegistrarDomainListPlugin).IsAssignableFrom(plugin));
        Assert.False(typeof(IRegistrarSuggestionsPlugin).IsAssignableFrom(plugin));
        Assert.False(typeof(IRegistrarChildNameserversPlugin).IsAssignableFrom(plugin));
        Assert.False(typeof(IRegistrarDnssecPlugin).IsAssignableFrom(plugin));
        Assert.False(typeof(IRegistrarRestorePlugin).IsAssignableFrom(plugin));
        Assert.False(typeof(IRegistrarBalancePlugin).IsAssignableFrom(plugin));
    }

    /// <summary>
    /// The plugin uses members of the SDK 3.19.0 contract (<c>RegistrarContact.PhoneNumber</c>), so it asks for host
    /// 0.12.0, the first release that ships them, and names the SDK it is built on.
    /// </summary>
    [Fact]
    public void Manifest_AsksForAHostThatKnowsTheMembers()
    {
        var manifest = Load();

        Assert.Equal("0.12.0", manifest.MinHostVersion);
        Assert.Equal("3.19.0", manifest.SdkPackageVersion);
    }

    /// <summary>The entry point names the plugin class.</summary>
    [Fact]
    public void Manifest_EntryPointIsThePluginClass()
    {
        var type = typeof(CentralNicRegistrarPlugin).Assembly.GetType(Load().EntryPoint);

        Assert.Equal(typeof(CentralNicRegistrarPlugin), type);
    }

    /// <summary>
    /// The plugin has the one public constructor the host activates, with the services the host hands over.
    /// </summary>
    [Fact]
    public void Plugin_HasOnePublicConstructorThatTakesTheHostServices()
    {
        var constructor = Assert.Single(typeof(CentralNicRegistrarPlugin).GetConstructors());

        var parameters = constructor.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
        Assert.Equal(
            new[]
            {
                typeof(IConfiguration),
                typeof(ILogger<CentralNicRegistrarPlugin>),
                typeof(IPanelTransport),
                typeof(IPluginStore),
            },
            parameters);
    }

    /// <summary>
    /// The settings are the login and the password, both secrets the host stores encrypted, and the OT&amp;E switch.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheSettingsTheHostMapsToTheConnection()
    {
        var settings = Load().GetSettings().ToDictionary(setting => setting.Key);

        Assert.Equal(
            new[] { CentralNicConfigKeys.Login, CentralNicConfigKeys.Password, CentralNicConfigKeys.TestMode },
            settings.Keys);
        Assert.Equal(PluginSettingType.Secret, settings[CentralNicConfigKeys.Login].Type);
        Assert.Equal(PluginSettingType.Secret, settings[CentralNicConfigKeys.Password].Type);
        Assert.Equal(PluginSettingType.Boolean, settings[CentralNicConfigKeys.TestMode].Type);
        Assert.True(settings[CentralNicConfigKeys.Login].Required);
        Assert.True(settings[CentralNicConfigKeys.Password].Required);
        Assert.False(settings[CentralNicConfigKeys.TestMode].Required);
        Assert.Equal(
            CentralNicConfigKeys.TestModeDefault.ToString().ToLowerInvariant(),
            settings[CentralNicConfigKeys.TestMode].Default);
    }

    /// <summary>Each setting declares the member of the connection it fills.</summary>
    [Fact]
    public void Manifest_DeclaresTheConnectionRoleOfEverySetting()
    {
        var roles = Load().GetSettings().ToDictionary(setting => setting.Key, setting => setting.ConnectionRole);

        Assert.Equal(RegistrarConnectionRole.AccountName, roles[CentralNicConfigKeys.Login]);
        Assert.Equal(RegistrarConnectionRole.ApiKey, roles[CentralNicConfigKeys.Password]);
        Assert.Equal(RegistrarConnectionRole.TestMode, roles[CentralNicConfigKeys.TestMode]);
        Assert.Equal(3, roles.Count);
    }

    /// <summary>Every label and help text the manifest points at is written in English, Russian and Armenian.</summary>
    [Fact]
    public void Manifest_EveryReferencedTextIsDefinedInEveryLocale()
    {
        var manifest = Load();
        var keys = ReferencedKeys(manifest);

        Assert.NotEmpty(keys);
        foreach (var locale in Locales)
        {
            var texts = manifest.Locales[locale];
            Assert.All(
                keys,
                key => Assert.False(string.IsNullOrWhiteSpace(texts.GetValueOrDefault(key)), locale + ": " + key));
        }
    }

    /// <summary>A locale holds no text the manifest does not point at, so no translation is left behind.</summary>
    [Fact]
    public void Manifest_NoLocaleHoldsATextNothingPointsAt()
    {
        var manifest = Load();
        var keys = ReferencedKeys(manifest).Order(StringComparer.Ordinal).ToList();

        foreach (var locale in Locales)
        {
            Assert.Equal(keys, manifest.Locales[locale].Keys.Order(StringComparer.Ordinal).ToList());
        }
    }

    /// <summary>The manifest version equals the assembly version, so a release cannot ship a stale manifest.</summary>
    [Fact]
    public void Manifest_VersionMatchesTheAssembly()
    {
        var assemblyVersion = typeof(CentralNicRegistrarPlugin).Assembly.GetName().Version
            ?? throw new InvalidOperationException("The assembly has no version.");

        Assert.Equal(
            Version.Parse(Load().Version),
            new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build));
    }

    /// <summary>The plugin is built against the SDK the pin names, and the pin is one exact version.</summary>
    [Fact]
    public void Plugin_IsBuiltAgainstThePinnedSdk()
    {
        var reference = typeof(CentralNicRegistrarPlugin).Assembly
            .GetReferencedAssemblies()
            .Single(name => name.Name == "Hostpanel.Sdk");
        var packages = RepositoryFiles.ReadText("Directory.Packages.props");

        Assert.Equal(3, reference.Version?.Major);
        Assert.Contains(
            "<PackageVersion Include=\"Hostpanel.Sdk\" Version=\"[3.19.0]\" />",
            packages,
            StringComparison.Ordinal);
    }
}
