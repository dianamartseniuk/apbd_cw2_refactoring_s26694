using System;
using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public class DiscountCalculator
    {
        public void Apply(
            PricingBreakdown pricing,
            Customer customer,
            SubscriptionPlan plan,
            int seatCount,
            bool useLoyaltyPoints)
        {
            pricing.DiscountAmount = 0m;

            ApplySegmentDiscount(pricing, customer, plan);
            ApplyLoyaltyDiscount(pricing, customer);
            ApplySeatDiscount(pricing, seatCount);
            ApplyPointsDiscount(pricing, customer, useLoyaltyPoints);
        }
        private static void ApplySegmentDiscount(
            PricingBreakdown pricing,
            Customer customer,
            SubscriptionPlan plan)
        {
            var segmentDiscounts = new Dictionary<string, (decimal rate, string note)>
            {
                ["Silver"] = (0.05m, "silver discount"),
                ["Gold"] = (0.10m, "gold discount"),
                ["Platinum"] = (0.15m, "platinum discount")
            };

            if (segmentDiscounts.TryGetValue(customer.Segment, out var discount))
            {
                ApplyPercentageDiscount(pricing, discount.rate, discount.note);
            }
            else if (customer.Segment == "Education" && plan.IsEducationEligible)
            {
                ApplyPercentageDiscount(pricing, 0.20m, "education discount");
            }
        }

        private static void ApplyLoyaltyDiscount(
            PricingBreakdown pricing,
            Customer customer)
        {
            if (customer.YearsWithCompany >= 5)
            {
                ApplyPercentageDiscount(pricing, 0.07m, "long-term loyalty discount");
            }
            else if (customer.YearsWithCompany >= 2)
            {
                ApplyPercentageDiscount(pricing, 0.03m, "basic loyalty discount");
            }
        }

        private static void ApplySeatDiscount(
            PricingBreakdown pricing,
            int seatCount)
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
                    ApplyPercentageDiscount(pricing, rate, note);
                    break;
                }
            }
        }

        private static void ApplyPointsDiscount(
            PricingBreakdown pricing,
            Customer customer,
            bool useLoyaltyPoints)
        {
            if (useLoyaltyPoints && customer.LoyaltyPoints > 0)
            {
                int pointsToUse = Math.Min(customer.LoyaltyPoints, 200);
                ApplyFixedDiscount(pricing, pointsToUse, $"loyalty points used: {pointsToUse}");
            }
        }

        private static void ApplyPercentageDiscount(
            PricingBreakdown pricing,
            decimal rate,
            string note)
        {
            pricing.DiscountAmount += pricing.BaseAmount * rate;
            pricing.NoteBuilder.Add(note);
        }

        private static void ApplyFixedDiscount(
            PricingBreakdown pricing,
            decimal amount,
            string note)
        {
            pricing.DiscountAmount += amount;
            pricing.NoteBuilder.Add(note);
        }
    }
}