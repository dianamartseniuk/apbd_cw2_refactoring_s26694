using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly DiscountCalculator _discountCalculator;
        private readonly PaymentFeeCalculator _paymentFeeCalculator;
        private readonly TaxRateProvider _taxRateProvider;
        private readonly IBillingGateway _billingGateway = new LegacyBillingGatewayAdapter();

        public SubscriptionRenewalService(
            DiscountCalculator discountCalculator,
            PaymentFeeCalculator paymentFeeCalculator,
            TaxRateProvider taxRateProvider,
            IBillingGateway billingGateway)
        {
            _discountCalculator = discountCalculator;
            _paymentFeeCalculator = paymentFeeCalculator;
            _taxRateProvider = taxRateProvider;
            _billingGateway = billingGateway;
        }

        public SubscriptionRenewalService()
            : this(
                new DiscountCalculator(),
                new PaymentFeeCalculator(),
                new TaxRateProvider(),
                new LegacyBillingGatewayAdapter())
        {
        }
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

            var pricing = new PricingBreakdown();
            pricing.BaseAmount = plan.CalculateBaseAmount(seatCount);
            
            var discountResult = _discountCalculator.Calculate(customer, plan, pricing.BaseAmount, seatCount, useLoyaltyPoints);            
            pricing.DiscountAmount = discountResult.DiscountAmount;
            pricing.Notes = discountResult.Notes;

            var subtotalResult = ApplyMinimumDiscountedSubtotal(
                pricing.BaseAmount,
                pricing.DiscountAmount,
                pricing.Notes);

            pricing.SubtotalAfterDiscount = subtotalResult.SubtotalAfterDiscount;
            pricing.Notes = subtotalResult.Notes;

            var supportFeeResult = CalculateSupportFee(
                includePremiumSupport,
                normalizedPlanCode,
                pricing.Notes);

            pricing.SupportFee = supportFeeResult.Amount;
            pricing.Notes = supportFeeResult.Notes;

            var paymentFeeResult = _paymentFeeCalculator.Calculate(
                normalizedPaymentMethod,
                pricing.SubtotalAfterDiscount,
                pricing.SupportFee,
                pricing.Notes);

            pricing.PaymentFee = paymentFeeResult.Amount;
            pricing.Notes = paymentFeeResult.Notes;

            decimal taxRate = _taxRateProvider.GetTaxRate(customer.Country);
            decimal taxBase = pricing.SubtotalAfterDiscount + pricing.SupportFee + pricing.PaymentFee;
            pricing.TaxAmount = taxBase * taxRate;
            pricing.FinalAmount = taxBase + pricing.TaxAmount;

            if (pricing.FinalAmount < 500m)
            {
                pricing.FinalAmount = 500m;
                pricing.Notes += "minimum invoice amount applied; ";
            }

            var invoice = BuildInvoice(
                customer,
                normalizedPlanCode,
                normalizedPaymentMethod,
                seatCount,
                customerId,
                pricing.BaseAmount,
                pricing.DiscountAmount,
                pricing.SupportFee,
                pricing.PaymentFee,
                pricing.TaxAmount,
                pricing.FinalAmount,
                pricing.Notes);

            SaveInvoice(invoice);
            SendInvoiceEmail(customer, invoice, normalizedPlanCode);

            return invoice;
        }
        private static SubscriptionPlan GetPlan(string normalizedPlanCode)
        {
            var planRepository = new SubscriptionPlanRepository();
            return planRepository.GetByCode(normalizedPlanCode);
        }

        private static Customer GetCustomer(int customerId)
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

        private void SaveInvoice(RenewalInvoice invoice)
        {
            _billingGateway.SaveInvoice(invoice);
        }

        private void SendInvoiceEmail(Customer customer, RenewalInvoice invoice, string normalizedPlanCode)
        {
            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                string subject = "Subscription renewal invoice";
                string body =
                    $"Hello {customer.FullName}, your renewal for plan {normalizedPlanCode} " +
                    $"has been prepared. Final amount: {invoice.FinalAmount:F2}.";

                _billingGateway.SendEmail(customer.Email, subject, body);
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
