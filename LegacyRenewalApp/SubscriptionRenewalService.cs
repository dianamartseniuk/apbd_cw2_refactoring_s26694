using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly PricingCalculator _pricingCalculator;
        private readonly DiscountCalculator _discountCalculator;
        private readonly IBillingGateway _billingGateway;
        private readonly CustomerRepository _customerRepository;
        private readonly SubscriptionPlanRepository _planRepository;

        public SubscriptionRenewalService(
            PricingCalculator pricingCalculator,
            DiscountCalculator discountCalculator,
            IBillingGateway billingGateway,
            CustomerRepository customerRepository,
            SubscriptionPlanRepository subscriptionPlanRepository)
        {
            _pricingCalculator = pricingCalculator;
            _discountCalculator = discountCalculator;
            _billingGateway = billingGateway;
            _customerRepository = customerRepository;
            _planRepository = subscriptionPlanRepository;
        }

        public SubscriptionRenewalService()
            : this(
                new PricingCalculator(),
                new DiscountCalculator(),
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
            EnsurePositive(customerId, "Customer id must be positive");
            EnsureRequired(planCode, "Plan code is required");
            EnsurePositive(seatCount, "Seat count must be positive");
            EnsureRequired(paymentMethod, "Payment method is required");

            string normalizedPlanCode = Normalize(planCode);
            string normalizedPaymentMethod = Normalize(paymentMethod);

            var customer = _customerRepository.GetById(customerId);
            var plan = _planRepository.GetByCode(normalizedPlanCode);

            customer.EnsureCanRenew();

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

            _pricingCalculator.ApplyMinimumDiscountedSubtotal(pricing);
            _pricingCalculator.ApplySupportFee(pricing, includePremiumSupport, normalizedPlanCode);
            _pricingCalculator.ApplyPaymentFee(pricing, normalizedPaymentMethod);
            _pricingCalculator.ApplyTax(pricing, customer.Country);
            _pricingCalculator.ApplyMinimumFinalAmount(pricing);

            var invoice = RenewalInvoice.Create(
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
        private static void EnsurePositive(int value, string message)
        {
            if (value <= 0)
            {
                throw new ArgumentException(message);
            }
        }

        private static void EnsureRequired(string value, string message)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(message);
            }
        }      
        private static string Normalize(string input)
        {
            return input.Trim().ToUpperInvariant();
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
