using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly DiscountCalculator _discountCalculator;
        private readonly PaymentFeeCalculator _paymentFeeCalculator;
        private readonly TaxCalculator _taxCalculator;
        private readonly IBillingGateway _billingGateway;
        private readonly RenewalInvoiceFactory _renewalInvoiceFactory;
        private readonly MinimumPricingPolicy _minimumPricingPolicy;
        private readonly SupportFeeCalculator _supportFeeCalculator;
        private readonly CustomerRepository _customerRepository;
        private readonly SubscriptionPlanRepository _planRepository;

        public SubscriptionRenewalService(
            DiscountCalculator discountCalculator,
            SupportFeeCalculator supportFeeCalculator,
            PaymentFeeCalculator paymentFeeCalculator,
            TaxCalculator taxCalculator,
            MinimumPricingPolicy minimumPricingPolicy,
            RenewalInvoiceFactory renewalInvoiceFactory,
            IBillingGateway billingGateway,
            CustomerRepository customerRepository,
            SubscriptionPlanRepository subscriptionPlanRepository)
        {
            _discountCalculator = discountCalculator;
            _supportFeeCalculator = supportFeeCalculator;
            _paymentFeeCalculator = paymentFeeCalculator;
            _taxCalculator = taxCalculator;
            _minimumPricingPolicy = minimumPricingPolicy;
            _renewalInvoiceFactory = renewalInvoiceFactory;
            _billingGateway = billingGateway;
            _customerRepository = customerRepository;
            _planRepository = subscriptionPlanRepository;
        }

        public SubscriptionRenewalService()
            : this(
                new DiscountCalculator(),
                new SupportFeeCalculator(),
                new PaymentFeeCalculator(),
                new TaxCalculator(new TaxRateProvider()),
                new MinimumPricingPolicy(),
                new RenewalInvoiceFactory(),
                new LegacyBillingGatewayAdapter(),
                new CustomerRepository(),
                new SubscriptionPlanRepository())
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

            var customer = _customerRepository.GetById(customerId);
            var plan = _planRepository.GetByCode(normalizedPlanCode);

            ValidateCustomerCanRenew(customer);

            var pricing = new PricingBreakdown
            {
                BaseAmount = plan.CalculateBaseAmount(seatCount)
            };

            _discountCalculator.Apply(
                pricing,
                customer,
                plan,
                seatCount,
                useLoyaltyPoints);

            _minimumPricingPolicy.ApplyMinimumDiscountedSubtotal(pricing);
            _supportFeeCalculator.Apply(pricing, includePremiumSupport, normalizedPlanCode);
            _paymentFeeCalculator.Apply(pricing, normalizedPaymentMethod);
            _taxCalculator.Apply(pricing, customer.Country);
            _minimumPricingPolicy.ApplyMinimumFinalAmount(pricing);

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
        private static void ValidateCustomerCanRenew(Customer customer)
        {
            if (!customer.IsActive)
            {
                throw new InvalidOperationException("Inactive customers cannot renew subscriptions");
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
    }
}
