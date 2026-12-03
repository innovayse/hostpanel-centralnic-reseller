using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.CentralNic.Domain;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Application;

/// <summary>
/// Remembers the transfers this plugin asked CentralNic Reseller to cancel, so a repeated cancel can be answered as
/// applied. StatusDomainTransfer reports a transfer only while it is pending, and the API documents no command that
/// reads a cancelled one, so after a cancel the API cannot tell it apart from a transfer that was never ordered.
/// </summary>
/// <remarks>
/// <para>
/// A marker is one key in the plugin's own store, named by a SHA-256 digest of the account login, the domain and the
/// host's order reference, so the key holds no name, no login and no reference, and stays inside the host's key rules.
/// It is written before TransferDomain <c>action=CANCEL</c> is sent, so an answer lost on the way back still leaves
/// it, and it is removed when the API refuses the cancel, so a refused cancel never turns a later not found into
/// applied. Its value is the time it was written, in seconds since the epoch.
/// </para>
/// <para>
/// A marker lasts <see cref="Retention"/>. A store with the advanced capabilities expires it itself; with any other
/// store the plugin reads the time it holds and treats an older marker as absent, removing it when it is read. A
/// marker the host never asks about again stays in a plain store until the plugin is reinstalled; each is one key.
/// </para>
/// </remarks>
internal sealed class CentralNicCancelledTransfers
{
    /// <summary>
    /// How long a cancel is remembered: the longest time to live the host allows. A repeat later than this is
    /// answered not found, as a transfer the API does not know.
    /// </summary>
    public static readonly TimeSpan Retention = PluginStoreLimits.MaxTimeToLive;

    /// <summary>The prefix of every marker key.</summary>
    private const string KeyPrefix = "centralnic:transfer-cancel:";

    /// <summary>The plugin's own store.</summary>
    private readonly IPluginStore _store;

    /// <summary>The clock a marker's age is measured with.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes a new instance of the <see cref="CentralNicCancelledTransfers"/> class.</summary>
    /// <param name="store">The plugin's own store.</param>
    /// <param name="time">The clock a marker's age is measured with.</param>
    public CentralNicCancelledTransfers(IPluginStore store, TimeProvider time)
    {
        _store = store;
        _time = time;
    }

    /// <summary>Records that a cancel of a transfer is about to be sent.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The normalized domain name.</param>
    /// <param name="orderReference">The host's reference of the order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the store holds the marker.</returns>
    /// <exception cref="PluginStoreQuotaException">The store is full; the cancel is then not sent.</exception>
    public async Task RecordAsync(
        CentralNicConnection connection,
        string domain,
        string orderReference,
        CancellationToken ct)
    {
        var key = KeyOf(connection, domain, orderReference);
        var value = _time.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        if (_store is IPluginStoreAdvanced advanced)
        {
            await advanced.SetAsync(key, value, Retention, ct);
            return;
        }

        await _store.SetAsync(key, value, ct);
    }

    /// <summary>Tells whether a cancel of a transfer was recorded within <see cref="Retention"/>.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The normalized domain name.</param>
    /// <param name="orderReference">The host's reference of the order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when a current marker exists.</returns>
    public async Task<bool> WasRecordedAsync(
        CentralNicConnection connection,
        string domain,
        string orderReference,
        CancellationToken ct)
    {
        var key = KeyOf(connection, domain, orderReference);
        var value = await _store.GetAsync(key, ct);
        if (value is null)
        {
            return false;
        }

        var isRead = long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds);
        var age = _time.GetUtcNow().ToUnixTimeSeconds() - seconds;
        if (isRead && age >= 0 && age < (long)Retention.TotalSeconds)
        {
            return true;
        }

        await _store.RemoveAsync(key, ct);
        return false;
    }

    /// <summary>Forgets a cancel the API refused.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The normalized domain name.</param>
    /// <param name="orderReference">The host's reference of the order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the marker is gone.</returns>
    public async Task ForgetAsync(
        CentralNicConnection connection,
        string domain,
        string orderReference,
        CancellationToken ct)
    {
        await _store.RemoveAsync(KeyOf(connection, domain, orderReference), ct);
    }

    /// <summary>Builds the store key of a marker.</summary>
    /// <param name="connection">The account.</param>
    /// <param name="domain">The normalized domain name.</param>
    /// <param name="orderReference">The host's reference of the order.</param>
    /// <returns>
    /// The prefix and the lowercase hex SHA-256 digest of the three values, each ended by a line feed.
    /// </returns>
    internal static string KeyOf(CentralNicConnection connection, string domain, string orderReference)
    {
        var text = connection.Login + "\n" + domain.ToLowerInvariant() + "\n" + orderReference + "\n";
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return KeyPrefix + Convert.ToHexString(digest).ToLowerInvariant();
    }
}
