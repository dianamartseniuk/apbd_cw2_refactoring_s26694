using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public class SupportFeeCalculator
    {
        private static readonly Dictionary<string, decimal> SupportFees = new()
        {
            ["START"] = 250m,
            ["PRO"] = 400m,
            ["ENTERPRISE"] = 700m
        };

        public void Apply(PricingBreakdown pricing, bool includePremiumSupport, string normalizedPlanCode)
        {
            pricing.SupportFee = 0m;

            if (!includePremiumSupport)
            {
                return;
            }

            if (SupportFees.TryGetValue(normalizedPlanCode, out var fee))
            {
                pricing.SupportFee = fee;
            }

            pricing.NoteBuilder.Add("premium support included");
        }
    }
}