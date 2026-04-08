namespace LegacyRenewalApp
{
    public class MinimumPricingPolicy
    {
        public void ApplyMinimumDiscountedSubtotal(PricingBreakdown pricing)
        {
            pricing.SubtotalAfterDiscount = pricing.BaseAmount - pricing.DiscountAmount;

            if (pricing.SubtotalAfterDiscount < 300m)
            {
                pricing.SubtotalAfterDiscount = 300m;
                pricing.NoteBuilder.Add("minimum discounted subtotal applied");
            }
        }

        public void ApplyMinimumFinalAmount(PricingBreakdown pricing)
        {
            if (pricing.FinalAmount < 500m)
            {
                pricing.FinalAmount = 500m;
                pricing.NoteBuilder.Add("minimum invoice amount applied");
            }
        }
    }
}