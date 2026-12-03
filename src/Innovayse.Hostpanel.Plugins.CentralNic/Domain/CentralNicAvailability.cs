namespace Innovayse.Hostpanel.Plugins.CentralNic.Domain;

/// <summary>What CheckDomain answered for a name.</summary>
/// <param name="IsAvailable">True for code 210 (free), false for code 211 (taken).</param>
/// <param name="PremiumAmount">The <c>X-FEE-AMOUNT</c> of a name whose <c>X-FEE-CLASS</c> is premium, or null.</param>
/// <param name="PremiumCurrency">The <c>X-FEE-CURRENCY</c> of that amount, or null.</param>
internal sealed record CentralNicAvailability(bool IsAvailable, decimal? PremiumAmount, string? PremiumCurrency);
