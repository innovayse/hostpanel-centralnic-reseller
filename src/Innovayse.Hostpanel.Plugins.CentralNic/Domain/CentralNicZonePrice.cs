using Hostpanel.Sdk.Plugins.Registrar;

namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>One row of QueryZoneList: the fees of the account for one zone.</summary>
/// <param name="Zone">The zone (<c>ZONE</c>), in lower case, for example <c>com</c>.</param>
/// <param name="Currency">The ISO 4217 code (<c>CURRENCY</c>).</param>
/// <param name="Setup">The one-off fee of a registration (<c>SETUP</c>).</param>
/// <param name="Annual">The fee of one year (<c>ANNUAL</c>).</param>
/// <param name="Transfer">The fee of a transfer in (<c>TRANSFER</c>).</param>
internal sealed record CentralNicZonePrice(
    string Zone,
    string Currency,
    decimal Setup,
    decimal Annual,
    decimal Transfer)
{
    /// <summary>
    /// Builds the price list entry of the zone for one year: a registration costs the setup fee and one year, a renewal
    /// one year, and a transfer the transfer fee. Longer periods are not answered, because the zone list states
    /// one-year fees and the plugin does not guess how a registry prices more years.
    /// </summary>
    /// <returns>The entry.</returns>
    public RegistrarTldPricing ToPricing()
    {
        return new RegistrarTldPricing(
            Zone,
            Currency,
            new Dictionary<int, decimal> { [CentralNicLimits.PriceYears] = Setup + Annual },
            new Dictionary<int, decimal> { [CentralNicLimits.PriceYears] = Transfer },
            new Dictionary<int, decimal> { [CentralNicLimits.PriceYears] = Annual });
    }
}
