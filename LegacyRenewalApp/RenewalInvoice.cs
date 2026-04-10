using System;

namespace LegacyRenewalApp
{
    public class RenewalInvoice
    {
        public string InvoiceNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string PlanCode { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public int SeatCount { get; set; }
        public decimal BaseAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal SupportFee { get; set; }
        public decimal PaymentFee { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public string Notes { get; set; } = string.Empty;
        public DateTime GeneratedAt { get; set; }
        public static RenewalInvoice Create(
            Customer customer,
            string normalizedPlanCode,
            string normalizedPaymentMethod,
            int seatCount,
            int customerId,
            PricingBreakdown pricing)
        {
            return new RenewalInvoice
            {
                InvoiceNumber = GenerateInvoiceNumber(customerId, normalizedPlanCode),
                CustomerName = customer.FullName,
                PlanCode = normalizedPlanCode,
                PaymentMethod = normalizedPaymentMethod,
                SeatCount = seatCount,
                BaseAmount = RoundMoney(pricing.BaseAmount),
                DiscountAmount = RoundMoney(pricing.DiscountAmount),
                SupportFee = RoundMoney(pricing.SupportFee),
                PaymentFee = RoundMoney(pricing.PaymentFee),
                TaxAmount = RoundMoney(pricing.TaxAmount),
                FinalAmount = RoundMoney(pricing.FinalAmount),
                Notes = pricing.Notes.Trim(),
                GeneratedAt = DateTime.UtcNow
            };
        }

        private static string GenerateInvoiceNumber(int customerId, string normalizedPlanCode)
        {
            return $"INV-{DateTime.UtcNow:yyyyMMdd}-{customerId}-{normalizedPlanCode}";
        }

        private static decimal RoundMoney(decimal value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        public override string ToString()
        {
            return $"InvoiceNumber={InvoiceNumber}, Customer={CustomerName}, Plan={PlanCode}, Seats={SeatCount}, FinalAmount={FinalAmount:F2}, Notes={Notes}";
        }
    }
}
