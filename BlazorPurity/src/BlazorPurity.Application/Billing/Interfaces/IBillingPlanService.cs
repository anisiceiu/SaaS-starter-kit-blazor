using BlazorPurity.Application.Billing.Models;

namespace BlazorPurity.Application.Billing;

public interface IBillingPlanService
{
    IReadOnlyList<BillingPlan> GetPlans();

    BillingPlan? GetPlan(string planCode);
}