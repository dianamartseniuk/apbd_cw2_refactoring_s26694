using System;
using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public class DiscountCalculator
    {
        public DiscountCalculationResult Calculate(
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

        private static void ApplyFixedDiscount(
            decimal amount,
            string note,
            ref decimal discountAmount,
            ref string notes)
        {
            discountAmount += amount;
            notes += note + "; ";
        }
    }
}