using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.CentralNic.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

/// <summary>
/// The plugin wired to a fake CentralNic Reseller API exactly as the host wires it, with a clock the test moves, and
/// the
/// connection, domains and contexts the tests need. Nothing here is mocked: the plugin and its client are real.
/// </summary>
internal sealed class CentralNicHarness
{
    /// <summary>The login of the account the fake accepts. Made up.</summary>
    public const string Login = "reseller-test-0001";

    /// <summary>The password of the account the fake accepts. Made up, with characters a form must escape.</summary>
    public const string Password = "Pa ss&w=rd+0001";

    /// <summary>The moment the clock of the plugin shows.</summary>
    public static readonly DateTimeOffset Now = new(2026, 11, 12, 10, 0, 0, TimeSpan.Zero);

    /// <summary>The longest a call may take in the harness; the clock must be advanced past it to miss it.</summary>
    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(30);

    /// <summary>Initializes a new instance of the <see cref="CentralNicHarness"/> class.</summary>
    /// <param name="store">The plugin's store, or null for an <see cref="InMemoryPluginStore"/>.</param>
    public CentralNicHarness(IPluginStore? store = null)
    {
        Store = store ?? new InMemoryPluginStore();
        Time = new FakeTimeProvider(Now);
        Server = new FakeCentralNicServer(Login, Password);
        Logger = new RecordingLogger<CentralNicRegistrarPlugin>();
        Plugin = new CentralNicRegistrarPlugin(
            new ConfigurationBuilder().Build(),
            Logger,
            new FakeTransport(Server),
            Store,
            Deadline,
            Time);
    }

    /// <summary>Gets the clock of the plugin, which shows <see cref="Now"/> until a test advances it.</summary>
    public FakeTimeProvider Time { get; }

    /// <summary>Gets the plugin's own store.</summary>
    public IPluginStore Store { get; }

    /// <summary>Gets the fake API.</summary>
    public FakeCentralNicServer Server { get; }

    /// <summary>Gets the logger the plugin writes to.</summary>
    public RecordingLogger<CentralNicRegistrarPlugin> Logger { get; }

    /// <summary>Gets the plugin under test.</summary>
    public CentralNicRegistrarPlugin Plugin { get; }

    /// <summary>Builds the account the way the host hands it over.</summary>
    /// <param name="testMode">Whether the OT&amp;E system was asked for.</param>
    /// <param name="password">The password, or null for the one the fake accepts.</param>
    /// <returns>The connection.</returns>
    public static RegistrarConnection Connection(bool testMode = false, string? password = null)
    {
        return new RegistrarConnection(Login, password ?? Password, null, null, testMode);
    }

    /// <summary>Builds the context of an operation on one domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The context, with the name as the reference.</returns>
    public static RegistrarDomainContext ContextOf(string name)
    {
        return new RegistrarDomainContext(Connection(), new RegistrarDomain(name, name));
    }

    /// <summary>Builds a made-up contact.</summary>
    /// <param name="email">The e-mail address.</param>
    /// <returns>The contact.</returns>
    public static RegistrarContact Contact(string email = "ada@example.org")
    {
        return new RegistrarContact(
            "Ada",
            "Example",
            null,
            email,
            "+1.5550100",
            "1 Example Street",
            null,
            "Exampletown",
            "EX",
            "12345",
            "US");
    }

    /// <summary>Builds a registration of one year with two nameservers.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The context.</returns>
    public static RegistrarRegisterContext Registration(string name)
    {
        return new RegistrarRegisterContext(
            Connection(),
            name,
            1,
            false,
            true,
            ["ns1.example.net", "ns2.example.net"],
            Contact());
    }

    /// <summary>Puts a domain in the account, with its registrant handle.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="setup">Changes the domain before it is stored, or null.</param>
    /// <returns>The domain, which the test may change further.</returns>
    public FakeDomain Hold(string name, Action<FakeDomain>? setup = null)
    {
        var domain = new FakeDomain();
        setup?.Invoke(domain);
        Server.AddContact(domain.OwnerContact, "ada@example.org");
        Server.Domains[name] = domain;
        return domain;
    }
}
