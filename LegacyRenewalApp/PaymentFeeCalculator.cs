using System;

namespace LegacyRenewalApp
{
    public class PaymentFeeCalculator
    {
        public void Apply(PricingBreakdown pricing, string normalizedPaymentMethod)
        {
            decimal feeBase = pricing.SubtotalAfterDiscount + pricing.SupportFee;

            switch (normalizedPaymentMethod)
            {
                case "CARD":
                    pricing.PaymentFee = feeBase * 0.02m;
                    pricing.NoteBuilder.Add("card payment fee");
                    break;

                case "BANK_TRANSFER":
                    pricing.PaymentFee = feeBase * 0.01m;
                    pricing.NoteBuilder.Add("bank transfer fee");
                    break;

                case "PAYPAL":
                    pricing.PaymentFee = feeBase * 0.035m;
                    pricing.NoteBuilder.Add("paypal fee");
                    break;

                case "INVOICE":
                    pricing.PaymentFee = 0m;
                    pricing.NoteBuilder.Add("invoice payment");
                    break;

                default:
                    throw new ArgumentException("Unsupported payment method");
            }
        }
    }
}