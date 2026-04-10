using System;
using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public class PricingCalculator
    {
        private static readonly Dictionary<string, decimal> SupportFees = new()
        {
            ["START"] = 250m,
            ["PRO"] = 400m,
            ["ENTERPRISE"] = 700m
        };

        private static readonly Dictionary<string, (decimal rate, string note)> PaymentMethods = new()
        {
            ["CARD"] = (0.02m, "card payment fee"),
            ["BANK_TRANSFER"] = (0.01m, "bank transfer fee"),
            ["PAYPAL"] = (0.035m, "paypal fee"),
            ["INVOICE"] = (0m, "invoice payment")
        };

        private static readonly Dictionary<string, decimal> TaxRates = new()
        {
            ["Poland"] = 0.23m,
            ["Germany"] = 0.19m,
            ["Czech Republic"] = 0.21m,
            ["Norway"] = 0.25m
        };

        private const decimal DefaultTaxRate = 0.20m;

        public void ApplyMinimumDiscountedSubtotal(PricingBreakdown pricing)
        {
            pricing.SubtotalAfterDiscount = pricing.BaseAmount - pricing.DiscountAmount;

            if (pricing.SubtotalAfterDiscount < 300m)
            {
                pricing.SubtotalAfterDiscount = 300m;
                pricing.NoteBuilder.Add("minimum discounted subtotal applied");
            }
        }

        public void ApplySupportFee(PricingBreakdown pricing, bool includePremiumSupport, string normalizedPlanCode)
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

        public void ApplyPaymentFee(PricingBreakdown pricing, string normalizedPaymentMethod)
        {
            if (!PaymentMethods.TryGetValue(normalizedPaymentMethod, out var config))
            {
                throw new ArgumentException("Unsupported payment method");
            }

            decimal feeBase = pricing.SubtotalAfterDiscount + pricing.SupportFee;
            pricing.PaymentFee = feeBase * config.rate;
            pricing.NoteBuilder.Add(config.note);
        }

        public void ApplyTax(PricingBreakdown pricing, string country)
        {
            decimal taxRate = TaxRates.TryGetValue(country, out var rate)
                ? rate
                : DefaultTaxRate;

            decimal taxBase = pricing.SubtotalAfterDiscount + pricing.SupportFee + pricing.PaymentFee;
            pricing.TaxAmount = taxBase * taxRate;
            pricing.FinalAmount = taxBase + pricing.TaxAmount;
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