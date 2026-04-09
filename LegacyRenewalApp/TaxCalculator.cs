using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public class TaxCalculator
    {
        private static readonly Dictionary<string, decimal> TaxRates = new()
        {
            ["Poland"] = 0.23m,
            ["Germany"] = 0.19m,
            ["Czech Republic"] = 0.21m,
            ["Norway"] = 0.25m
        };

        private const decimal DefaultTaxRate = 0.20m;

        public void Apply(PricingBreakdown pricing, string country)
        {
            decimal taxRate = TaxRates.TryGetValue(country, out var rate)
                ? rate
                : DefaultTaxRate;

            decimal taxBase = pricing.SubtotalAfterDiscount
                            + pricing.SupportFee
                            + pricing.PaymentFee;

            pricing.TaxAmount = taxBase * taxRate;
            pricing.FinalAmount = taxBase + pricing.TaxAmount;
        }
    }
}