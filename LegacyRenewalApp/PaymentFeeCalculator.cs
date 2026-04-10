using System;
using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public class PaymentFeeCalculator
    {
        private static readonly Dictionary<string, (decimal rate, string note)> PaymentMethods = new()
        {
            ["CARD"] = (0.02m, "card payment fee"),
            ["BANK_TRANSFER"] = (0.01m, "bank transfer fee"),
            ["PAYPAL"] = (0.035m, "paypal fee"),
            ["INVOICE"] = (0m, "invoice payment")
        };

        public void Apply(PricingBreakdown pricing, string normalizedPaymentMethod)
        {
            if (!PaymentMethods.TryGetValue(normalizedPaymentMethod, out var config))
            {
                throw new ArgumentException("Unsupported payment method");
            }

            decimal feeBase = pricing.SubtotalAfterDiscount + pricing.SupportFee;
            pricing.PaymentFee = feeBase * config.rate;
            pricing.NoteBuilder.Add(config.note);
        }
    }
}