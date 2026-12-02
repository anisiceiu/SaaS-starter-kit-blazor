using BlazorPurity.Application.Billing;
using BlazorPurity.Application.Billing.Models;

namespace BlazorPurity.Infrastructure.Billing;

public sealed class BillingPlanService : IBillingPlanService
{
    private static readonly IReadOnlyList<BillingPlan> Plans =
    [
        new BillingPlan
        {
            Code = "Free",
            Name = "Free",
            Description = "Basic features for getting started.",
            IsFree = true
        },
        new BillingPlan
        {
            Code = "Pro",
            Name = "Pro",
            Description = "Advanced features for individual users.",
            SupportsMonthlyBilling = true,
            SupportsYearlyBilling = true
        },
        new BillingPlan
        {
            Code = "Business",
            Name = "Business",
            Description = "Advanced capabilities for businesses.",
            SupportsMonthlyBilling = true,
            SupportsYearlyBilling = true
        }
    ];

    public IReadOnlyList<BillingPlan> GetPlans()
    {
        return Plans;
    }

    public BillingPlan? GetPlan(string planCode)
    {
        return Plans.FirstOrDefault(
            x => x.Code.Equals(
                planCode,
                StringComparison.OrdinalIgnoreCase));
    }
}