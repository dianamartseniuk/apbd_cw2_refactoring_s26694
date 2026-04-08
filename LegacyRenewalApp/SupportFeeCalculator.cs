namespace LegacyRenewalApp
{
    public class SupportFeeCalculator
    {
        public void Apply(PricingBreakdown pricing, bool includePremiumSupport, string normalizedPlanCode)
        {
            pricing.SupportFee = 0m;

            if (includePremiumSupport)
            {
                switch (normalizedPlanCode)
                {
                    case "START":
                        pricing.SupportFee = 250m;
                        break;
                    case "PRO":
                        pricing.SupportFee = 400m;
                        break;
                    case "ENTERPRISE":
                        pricing.SupportFee = 700m;
                        break;
                }

                pricing.NoteBuilder.Add("premium support included");
            }
        }
    }
}