using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;
using Innovayse.Hostpanel.Plugins.CentralNic.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// The CentralNic Reseller domain registrar plugin: the entry point named in <c>plugin.json</c>. It implements the
/// domain operations of <see cref="IRegistrarOperationsPlugin"/>, the DNS zone switch of
/// <see cref="IRegistrarDnsManagementPlugin"/> and the forwarding rules of
/// <see cref="IRegistrarEmailForwardingPlugin"/>, and hands each operation to the class that owns it. It is the one
/// place that composes the Infrastructure client.
/// </summary>
/// <remarks>
/// <para>
/// One plugin serves one CentralNic Reseller account, which arrives in every call as a
/// <see cref="RegistrarConnection"/>: the login as the account name, the password as the API key, and the OT&amp;E
/// switch as the test mode. The only state the plugin keeps between calls is a marker per transfer cancel it sent,
/// in the plugin wide <see cref="IPluginStore"/> the host hands it (see <see cref="CentralNicCancelledTransfers"/>).
/// A refusal, a domain the account does not hold and an operation the API lacks are outcomes; the plugin throws only
/// when it does not know what happened, so the host keeps the order pending and retries. The password, the
/// authorization code, the contacts and the API's own sentences never reach a result, a log line or an exception
/// message.
/// </para>
/// <para>
/// Not implemented, and not declared in the manifest: <see cref="IRegistrarWhoisPlugin"/>, because the API has no
/// command that looks up the WHOIS record of an arbitrary name; WHOIS privacy, because no documented command parameter
/// switches it; and the domain list, suggestions, child nameservers, DNSSEC, restore and balance, which the plugin
/// was not asked for.
/// </para>
/// </remarks>
public sealed class CentralNicRegistrarPlugin : RegistrarProviderBase,
    IRegistrarOperationsPlugin,
    IRegistrarDnsManagementPlugin,
    IRegistrarEmailForwardingPlugin,
    IPluginStatus
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "centralnic-reseller";

    /// <summary>The operations that sell a domain.</summary>
    private readonly CentralNicOrderOperations _orders;

    /// <summary>The operations that read or change the settings of a domain.</summary>
    private readonly CentralNicSettingsOperations _settings;

    /// <summary>The DNS operations.</summary>
    private readonly CentralNicDnsOperations _dns;

    /// <summary>The e-mail forwarding operations.</summary>
    private readonly CentralNicMailForwardingOperations _forwarding;

    /// <summary>The connection test.</summary>
    private readonly CentralNicAccountOperations _account;

    /// <summary>Initializes the plugin; the host builds it from its configuration and its transport.</summary>
    /// <param name="configuration">Composed configuration carrying the plugin settings.</param>
    /// <param name="logger">Structured logger, also used by the API client.</param>
    /// <param name="transport">The host's transport, the only way the plugin reaches the API.</param>
    /// <param name="store">The plugin's own store, plugin wide, where the cancelled transfers are remembered.</param>
    public CentralNicRegistrarPlugin(
        IConfiguration configuration,
        ILogger<CentralNicRegistrarPlugin> logger,
        IPanelTransport transport,
        IPluginStore store)
        : this(configuration, logger, transport, store, CentralNicLimits.ResponseDeadline, TimeProvider.System)
    {
    }

    /// <summary>Initializes the plugin with the deadline and the clock chosen by the caller.</summary>
    /// <param name="configuration">Composed configuration carrying the plugin settings.</param>
    /// <param name="logger">Structured logger, also used by the API client.</param>
    /// <param name="transport">The host's transport, the only way the plugin reaches the API.</param>
    /// <param name="store">The plugin's own store, plugin wide, where the cancelled transfers are remembered.</param>
    /// <param name="deadline">The longest a whole call may take.</param>
    /// <param name="time">The clock the deadline of a call runs on.</param>
    internal CentralNicRegistrarPlugin(
        IConfiguration configuration,
        ILogger<CentralNicRegistrarPlugin> logger,
        IPanelTransport transport,
        IPluginStore store,
        TimeSpan deadline,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        var api = new CentralNicApiClient(new CentralNicHttp(transport, deadline, time), logger);
        var loader = new CentralNicDomainLoader(api);
        var contacts = new CentralNicContactHandles(api);
        _orders = new CentralNicOrderOperations(
            api,
            loader,
            contacts,
            new CentralNicCancelledTransfers(store, time));
        _settings = new CentralNicSettingsOperations(api, loader, contacts);
        _dns = new CentralNicDnsOperations(api, loader);
        _forwarding = new CentralNicMailForwardingOperations(api, loader);
        _account = new CentralNicAccountOperations(api, logger);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        return _orders.CheckAvailabilityAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
        CancellationToken ct)
    {
        return _orders.RegisterAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        return _orders.TransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        return _orders.RenewAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _orders.CheckDomainActiveAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _orders.CancelTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.InitiateOutgoingTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarEppCode, RegistrarRefusalReason>> GetEppCodeAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.GetEppCodeAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        return _settings.SetNameserversAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetAutoRenewAsync(context, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Not supported: the ModifyDomain page documents no WHOIS privacy parameter (only <c>x-whois-url</c>,
    /// <c>x-whois-rsp</c> and <c>x-whois-banner</c>), so the plugin does not send an undocumented one.
    /// </remarks>
    public Task<OperationResult<RegistrarRefusalReason>> SetWhoisPrivacyAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return Task.FromResult(OperationResult<RegistrarRefusalReason>.NotSupported());
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _settings.SetRegistrarLockAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _settings.GetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        return _settings.SetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _dns.GetDnsRecordsAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        return _dns.AddDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        return _dns.UpdateDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        return _dns.DeleteDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>> GetTldPricingAsync(
        RegistrarPricingContext context,
        CancellationToken ct)
    {
        return _orders.GetTldPricingAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        return _account.TestConnectionAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetDnsManagementAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _dns.SetDnsManagementAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetEmailForwardingAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _forwarding.SetEmailForwardingAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> AddEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        return _forwarding.AddEmailForwardingRuleAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> UpdateEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        return _forwarding.UpdateEmailForwardingRuleAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> DeleteEmailForwardingRuleAsync(
        RegistrarEmailForwardingRemovalContext context,
        CancellationToken ct)
    {
        return _forwarding.DeleteEmailForwardingRuleAsync(context, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Reads the saved settings (the status check has no connection to take them from) and runs the connection test
    /// with them. The detail never carries the login, the password or a word the API wrote.
    /// </remarks>
    public async Task<PluginStatusReport> GetStatusAsync(CancellationToken ct)
    {
        var testMode = bool.TryParse(GetConfig(CentralNicConfigKeys.TestMode), out var saved)
            ? saved
            : CentralNicConfigKeys.TestModeDefault;
        var connection = new RegistrarConnection(
            GetConfig(CentralNicConfigKeys.Login),
            GetConfig(CentralNicConfigKeys.Password),
            null,
            null,
            testMode);
        var test = await TestConnectionAsync(new RegistrarTestConnectionContext(connection), ct);
        return CentralNicStatusReports.From(test, testMode);
    }
}
