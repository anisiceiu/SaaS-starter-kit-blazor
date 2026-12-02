namespace BlazorPurity.Application.Billing.Models;

public sealed class BillingPlan
{
    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public bool IsFree { get; init; }

    public bool SupportsMonthlyBilling { get; init; }

    public bool SupportsYearlyBilling { get; init; }
}