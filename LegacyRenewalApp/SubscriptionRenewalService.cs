using System;
using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        public RenewalInvoice CreateRenewalInvoice(
            int customerId,
            string planCode,
            int seatCount,
            string paymentMethod,
            bool includePremiumSupport,
            bool useLoyaltyPoints)
        {
            ValidateInputs(customerId, planCode, seatCount, paymentMethod);

            string normalizedPlanCode = Normalize(planCode);
            string normalizedPaymentMethod = Normalize(paymentMethod);

            var customer = GetCustomer(customerId);
            var plan = GetPlan(normalizedPlanCode);

            ValidateCustomerCanRenew(customer);

            decimal baseAmount = plan.CalculateBaseAmount(seatCount);
            
            var discountResult = CalculateDiscounts(customer, plan, baseAmount, seatCount, useLoyaltyPoints);
            decimal discountAmount = discountResult.DiscountAmount;
            string notes = discountResult.Notes;

            decimal subtotalAfterDiscount = baseAmount - discountAmount;
            if (subtotalAfterDiscount < 300m)
            {
                subtotalAfterDiscount = 300m;
                notes += "minimum discounted subtotal applied; ";
            }

            var supportFeeResult = CalculateSupportFee(includePremiumSupport, normalizedPlanCode, notes);
            decimal supportFee = supportFeeResult.Amount;
            notes = supportFeeResult.Notes;

            var paymentFeeResult = CalculatePaymentFee(
                normalizedPaymentMethod,
                subtotalAfterDiscount,
                supportFee,
                notes);

            decimal paymentFee = paymentFeeResult.Amount;
            notes = paymentFeeResult.Notes;

            decimal taxRate = GetTaxRate(customer.Country);

            decimal taxBase = subtotalAfterDiscount + supportFee + paymentFee;
            decimal taxAmount = taxBase * taxRate;
            decimal finalAmount = taxBase + taxAmount;

            if (finalAmount < 500m)
            {
                finalAmount = 500m;
                notes += "minimum invoice amount applied; ";
            }

            var invoice = BuildInvoice(
                customer,
                normalizedPlanCode,
                normalizedPaymentMethod,
                seatCount,
                customerId,
                baseAmount,
                discountAmount,
                supportFee,
                paymentFee,
                taxAmount,
                finalAmount,
                notes);

            SaveInvoice(invoice);
            SendInvoiceEmail(customer, invoice, normalizedPlanCode);

            return invoice;
        }
        private SubscriptionPlan GetPlan(string normalizedPlanCode)
        {
            var planRepository = new SubscriptionPlanRepository();
            return planRepository.GetByCode(normalizedPlanCode);
        }

        private Customer GetCustomer(int customerId)
        {
            var customerRepository = new CustomerRepository();
            return customerRepository.GetById(customerId);        
        }
        private static void ValidateInputs(int customerId, string planCode, int seatCount, string paymentMethod)
        {
            if (customerId <= 0)
            {
                throw new ArgumentException("Customer id must be positive");
            }

            if (string.IsNullOrWhiteSpace(planCode))
            {
                throw new ArgumentException("Plan code is required");
            }

            if (seatCount <= 0)
            {
                throw new ArgumentException("Seat count must be positive");
            }

            if (string.IsNullOrWhiteSpace(paymentMethod))
            {
                throw new ArgumentException("Payment method is required");
            }
        }

        private static string Normalize(string input)
        {
            return input.Trim().ToUpperInvariant();
        }
        private void ValidateCustomerCanRenew(Customer customer)
        {
            if (!customer.IsActive)
            {
                throw new InvalidOperationException("Inactive customers cannot renew subscriptions");
            }        
        }

        private static void ApplyDiscount(
        decimal baseAmount,
        decimal rate,
        string note,
        ref decimal discountAmount,
        ref string notes)
        {
            discountAmount += baseAmount * rate;
            notes += note + "; ";
        }

        private static void ApplySegmentDiscount(
            Customer customer,
            SubscriptionPlan plan,
            decimal baseAmount,
            ref decimal discountAmount,
            ref string notes)
        {
            var segmentDiscounts = new Dictionary<string, (decimal rate, string note)>
            {
                ["Silver"] = (0.05m, "silver discount"),
                ["Gold"] = (0.10m, "gold discount"),
                ["Platinum"] = (0.15m, "platinum discount")
            };

            if (segmentDiscounts.TryGetValue(customer.Segment, out var discount))
            {
                ApplyDiscount(baseAmount, discount.rate, discount.note, ref discountAmount, ref notes);
            }
            else if (customer.Segment == "Education" && plan.IsEducationEligible)
            {
                ApplyDiscount(baseAmount, 0.20m, "education discount", ref discountAmount, ref notes);
            }
        }

        private static void ApplyLoyaltyDiscount(
            Customer customer,
            decimal baseAmount,
            ref decimal discountAmount,
            ref string notes)
        {
            if (customer.YearsWithCompany >= 5)
            {
                ApplyDiscount(baseAmount, 0.07m, "long-term loyalty discount", ref discountAmount, ref notes);
            }
            else if (customer.YearsWithCompany >= 2)
            {
                ApplyDiscount(baseAmount, 0.03m, "basic loyalty discount", ref discountAmount, ref notes);
            }
        }

        private static void ApplySeatDiscount(
            int seatCount,
            decimal baseAmount,
            ref decimal discountAmount,
            ref string notes)
        {
            var seatDiscounts = new List<(int minSeats, decimal rate, string note)>
            {
                (50, 0.12m, "large team discount"),
                (20, 0.08m, "medium team discount"),
                (10, 0.04m, "small team discount")
            };

            foreach (var (minSeats, rate, note) in seatDiscounts)
            {
                if (seatCount >= minSeats)
                {
                    ApplyDiscount(baseAmount, rate, note, ref discountAmount, ref notes);
                    break;
                }
            }
        }

        private static void ApplyPointsDiscount(
            Customer customer,
            bool useLoyaltyPoints,
            ref decimal discountAmount,
            ref string notes)
        {
            if (useLoyaltyPoints && customer.LoyaltyPoints > 0)
            {
                int pointsToUse = Math.Min(customer.LoyaltyPoints, 200);
                ApplyFixedDiscount(pointsToUse, $"loyalty points used: {pointsToUse}", ref discountAmount, ref notes);
            }
        }

        private static void ApplyFixedDiscount(
            decimal amount,
            string note,
            ref decimal discountAmount,
            ref string notes)
        {
            discountAmount += amount;
            notes += note + "; ";
        }

        private static DiscountCalculationResult CalculateDiscounts(
            Customer customer,
            SubscriptionPlan plan,
            decimal baseAmount,
            int seatCount,
            bool useLoyaltyPoints)
        {
            decimal discountAmount = 0m;
            string notes = string.Empty;

            ApplySegmentDiscount(customer, plan, baseAmount, ref discountAmount, ref notes);
            ApplyLoyaltyDiscount(customer, baseAmount, ref discountAmount, ref notes);
            ApplySeatDiscount(seatCount, baseAmount, ref discountAmount, ref notes);
            ApplyPointsDiscount(customer, useLoyaltyPoints, ref discountAmount, ref notes);

            return new DiscountCalculationResult
            {
                DiscountAmount = discountAmount,
                Notes = notes
            };
        }

        private static FeeCalculationResult CalculateSupportFee(
            bool includePremiumSupport,
            string normalizedPlanCode,
            string notes)
        {
            decimal supportFee = 0m;

            if (includePremiumSupport)
            {
                switch (normalizedPlanCode)
                {
                    case "START":
                        supportFee = 250m;
                        break;
                    case "PRO":
                        supportFee = 400m;
                        break;
                    case "ENTERPRISE":
                        supportFee = 700m;
                        break;
                }

                notes += "premium support included; ";
            }

            return new FeeCalculationResult
            {
                Amount = supportFee,
                Notes = notes
            };
        }

        private static FeeCalculationResult CalculatePaymentFee(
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

        private static decimal GetTaxRate(string country)
        {
            switch (country)
            {
                case "Poland":
                    return 0.23m;
                case "Germany":
                    return 0.19m;
                case "Czech Republic":
                    return 0.21m;
                case "Norway":
                    return 0.25m;
                default:
                    return 0.20m;
            }
        }

        private static RenewalInvoice BuildInvoice(
            Customer customer,
            string normalizedPlanCode,
            string normalizedPaymentMethod,
            int seatCount,
            int customerId,
            decimal baseAmount,
            decimal discountAmount,
            decimal supportFee,
            decimal paymentFee,
            decimal taxAmount,
            decimal finalAmount,
            string notes)
        {
            return new RenewalInvoice
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{customerId}-{normalizedPlanCode}",
                CustomerName = customer.FullName,
                PlanCode = normalizedPlanCode,
                PaymentMethod = normalizedPaymentMethod,
                SeatCount = seatCount,
                BaseAmount = Math.Round(baseAmount, 2, MidpointRounding.AwayFromZero),
                DiscountAmount = Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero),
                SupportFee = Math.Round(supportFee, 2, MidpointRounding.AwayFromZero),
                PaymentFee = Math.Round(paymentFee, 2, MidpointRounding.AwayFromZero),
                TaxAmount = Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero),
                FinalAmount = Math.Round(finalAmount, 2, MidpointRounding.AwayFromZero),
                Notes = notes.Trim(),
                GeneratedAt = DateTime.UtcNow
            };
        }

        private static void SaveInvoice(RenewalInvoice invoice)
        {
            LegacyBillingGateway.SaveInvoice(invoice);
        }

        private static void SendInvoiceEmail(Customer customer, RenewalInvoice invoice, string normalizedPlanCode)
        {
            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                string subject = "Subscription renewal invoice";
                string body =
                    $"Hello {customer.FullName}, your renewal for plan {normalizedPlanCode} " +
                    $"has been prepared. Final amount: {invoice.FinalAmount:F2}.";

                LegacyBillingGateway.SendEmail(customer.Email, subject, body);
            }
        }

        private static MinimumSubtotalResult ApplyMinimumDiscountedSubtotal(
            decimal baseAmount,
            decimal discountAmount,
            string notes)
        {
            decimal subtotalAfterDiscount = baseAmount - discountAmount;

            if (subtotalAfterDiscount < 300m)
            {
                subtotalAfterDiscount = 300m;
                notes += "minimum discounted subtotal applied; ";
            }

            return new MinimumSubtotalResult
            {
                SubtotalAfterDiscount = subtotalAfterDiscount,
                Notes = notes
            };
        }
    }
    public class DiscountCalculationResult
    {
        public decimal DiscountAmount { get; set; }
        public string Notes { get; set; } = string.Empty;
    }

    public class FeeCalculationResult
    {
        public decimal Amount { get; set; }
        public string Notes { get; set; } = string.Empty;
    }

    public class MinimumSubtotalResult
    {
        public decimal SubtotalAfterDiscount { get; set; }
        public string Notes { get; set; } = string.Empty;
    }
}
