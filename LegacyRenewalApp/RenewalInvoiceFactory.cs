using System;

namespace LegacyRenewalApp
{
    public class RenewalInvoiceFactory
    {
        public RenewalInvoice Create(
            Customer customer,
            string normalizedPlanCode,
            string normalizedPaymentMethod,
            int seatCount,
            int customerId,
            PricingBreakdown pricing)
        {
            return new RenewalInvoice
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{customerId}-{normalizedPlanCode}",
                CustomerName = customer.FullName,
                PlanCode = normalizedPlanCode,
                PaymentMethod = normalizedPaymentMethod,
                SeatCount = seatCount,
                BaseAmount = Math.Round(pricing.BaseAmount, 2, MidpointRounding.AwayFromZero),
                DiscountAmount = Math.Round(pricing.DiscountAmount, 2, MidpointRounding.AwayFromZero),
                SupportFee = Math.Round(pricing.SupportFee, 2, MidpointRounding.AwayFromZero),
                PaymentFee = Math.Round(pricing.PaymentFee, 2, MidpointRounding.AwayFromZero),
                TaxAmount = Math.Round(pricing.TaxAmount, 2, MidpointRounding.AwayFromZero),
                FinalAmount = Math.Round(pricing.FinalAmount, 2, MidpointRounding.AwayFromZero),
                Notes = pricing.Notes.Trim(),
                GeneratedAt = DateTime.UtcNow
            };
        }
    }
}