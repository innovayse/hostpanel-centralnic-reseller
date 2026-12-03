using Hostpanel.Sdk.Plugins.Store;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Tests.Support;

/// <summary>
/// A store with only the plain capabilities of <see cref="IPluginStore"/>: no time to live, no listing, no
/// conditional write, as an older host hands it over.
/// </summary>
internal sealed class PlainPluginStore : IPluginStore
{
    /// <summary>The values written so far, by key.</summary>
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    /// <summary>Gets the values the store holds, by key.</summary>
    public IReadOnlyDictionary<string, string> Values => _values;

    /// <inheritdoc/>
    public Task<string?> GetAsync(string key, CancellationToken ct)
    {
        return Task.FromResult(_values.TryGetValue(key, out var value) ? value : null);
    }

    /// <inheritdoc/>
    public Task SetAsync(string key, string value, CancellationToken ct)
    {
        _values[key] = value;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<bool> RemoveAsync(string key, CancellationToken ct)
    {
        return Task.FromResult(_values.Remove(key));
    }
}
