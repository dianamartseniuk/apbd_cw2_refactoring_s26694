using System;

namespace LegacyRenewalApp
{
    public class PaymentFeeCalculator
    {
        public FeeCalculationResult Calculate(
            string normalizedPaymentMethod,
            decimal subtotalAfterDiscount,
            decimal supportFee,
            string notes)
        {
            decimal feeBase = subtotalAfterDiscount + supportFee;
            decimal paymentFee;

            switch (normalizedPaymentMethod)
            {
                case "CARD":
                    paymentFee = feeBase * 0.02m;
                    notes += "card payment fee; ";
                    break;

                case "BANK_TRANSFER":
                    paymentFee = feeBase * 0.01m;
                    notes += "bank transfer fee; ";
                    break;

                case "PAYPAL":
                    paymentFee = feeBase * 0.035m;
                    notes += "paypal fee; ";
                    break;

                case "INVOICE":
                    paymentFee = 0m;
                    notes += "invoice payment; ";
                    break;

                default:
                    throw new ArgumentException("Unsupported payment method");
            }

            return new FeeCalculationResult
            {
                Amount = paymentFee,
                Notes = notes
            };
        }
    }
}