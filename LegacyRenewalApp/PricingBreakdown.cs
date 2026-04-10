namespace LegacyRenewalApp
{
    public class PricingBreakdown
    {
        public decimal BaseAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal SubtotalAfterDiscount { get; set; }
        public decimal SupportFee { get; set; }
        public decimal PaymentFee { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public NoteBuilder NoteBuilder { get; } = new NoteBuilder();

        public string Notes
        {
            get => NoteBuilder.Build();
            set
            {
                NoteBuilder.AddRangeFromText(value);
            }
        }

        public void ApplyMinimumDiscountedSubtotal()
        {
            SubtotalAfterDiscount = BaseAmount - DiscountAmount;

            if (SubtotalAfterDiscount < 300m)
            {
                SubtotalAfterDiscount = 300m;
                NoteBuilder.Add("minimum discounted subtotal applied");
            }
        }

        public void ApplyMinimumFinalAmount()
        {
            if (FinalAmount < 500m)
            {
                FinalAmount = 500m;
                NoteBuilder.Add("minimum invoice amount applied");
            }
        }
    }
}