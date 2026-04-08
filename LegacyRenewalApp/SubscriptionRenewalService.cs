using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly DiscountCalculator _discountCalculator;
        private readonly PaymentFeeCalculator _paymentFeeCalculator;
        private readonly TaxRateProvider _taxRateProvider;
        private readonly IBillingGateway _billingGateway = new LegacyBillingGatewayAdapter();
        private readonly RenewalInvoiceFactory _renewalInvoiceFactory;

        public SubscriptionRenewalService(
            DiscountCalculator discountCalculator,
            PaymentFeeCalculator paymentFeeCalculator,
            TaxRateProvider taxRateProvider,
            RenewalInvoiceFactory renewalInvoiceFactory,
            IBillingGateway billingGateway)
        {
            _discountCalculator = discountCalculator;
            _paymentFeeCalculator = paymentFeeCalculator;
            _taxRateProvider = taxRateProvider;
            _renewalInvoiceFactory = renewalInvoiceFactory;
            _billingGateway = billingGateway;
        }

        public SubscriptionRenewalService()
            : this(
                new DiscountCalculator(),
                new PaymentFeeCalculator(),
                new TaxRateProvider(),
                new RenewalInvoiceFactory(),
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
            
            _discountCalculator.Apply(
                pricing,
                customer,
                plan,
                seatCount,
                useLoyaltyPoints);

            ApplyMinimumDiscountedSubtotal(pricing);

            ApplySupportFee(pricing, includePremiumSupport, normalizedPlanCode);

            _paymentFeeCalculator.Apply(pricing, normalizedPaymentMethod);

            decimal taxRate = _taxRateProvider.GetTaxRate(customer.Country);
            decimal taxBase = pricing.SubtotalAfterDiscount + pricing.SupportFee + pricing.PaymentFee;
            pricing.TaxAmount = taxBase * taxRate;
            pricing.FinalAmount = taxBase + pricing.TaxAmount;

            ApplyMinimumFinalAmount(pricing);

            var invoice = _renewalInvoiceFactory.Create(
                customer,
                normalizedPlanCode,
                normalizedPaymentMethod,
                seatCount,
                customerId,
                pricing);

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

        private static void ApplySupportFee(
            PricingBreakdown pricing,
            bool includePremiumSupport,
            string normalizedPlanCode)
        {
            pricing.SupportFee = 0m;

            if (includePremiumSupport)
            {
                switch (normalizedPlanCode)
                {
                    case "START":
                        pricing.SupportFee = 250m;
                        break;
                    case "PRO":
                        pricing.SupportFee = 400m;
                        break;
                    case "ENTERPRISE":
                        pricing.SupportFee = 700m;
                        break;
                }

                pricing.NoteBuilder.Add("premium support included");
            }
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

        private static void ApplyMinimumDiscountedSubtotal(PricingBreakdown pricing)
        {
            pricing.SubtotalAfterDiscount = pricing.BaseAmount - pricing.DiscountAmount;

            if (pricing.SubtotalAfterDiscount < 300m)
            {
                pricing.SubtotalAfterDiscount = 300m;
                pricing.NoteBuilder.Add("minimum discounted subtotal applied");
            }
        }

        private static void ApplyMinimumFinalAmount(PricingBreakdown pricing)
        {
            if (pricing.FinalAmount < 500m)
            {
                pricing.FinalAmount = 500m;
                pricing.NoteBuilder.Add("minimum invoice amount applied");
            }
        }
    }
}
