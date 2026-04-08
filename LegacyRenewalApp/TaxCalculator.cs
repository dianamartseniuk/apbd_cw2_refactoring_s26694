namespace LegacyRenewalApp
{
    public class TaxCalculator
    {
        private readonly TaxRateProvider _taxRateProvider;

        public TaxCalculator(TaxRateProvider taxRateProvider)
        {
            _taxRateProvider = taxRateProvider;
        }

        public void Apply(PricingBreakdown pricing, string country)
        {
            decimal taxRate = _taxRateProvider.GetTaxRate(country);

            decimal taxBase = pricing.SubtotalAfterDiscount
                            + pricing.SupportFee
                            + pricing.PaymentFee;

            pricing.TaxAmount = taxBase * taxRate;
            pricing.FinalAmount = taxBase + pricing.TaxAmount;
        }
    }
}