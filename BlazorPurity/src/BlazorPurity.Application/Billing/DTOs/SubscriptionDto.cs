namespace BlazorPurity.Application.Billing.DTOs;

public sealed class SubscriptionDto
{
   
    
    public long Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string PlanCode { get; set; } = "Free";

    public string PlanName { get; set; } = "Free";

    public string Status { get; set; } = "inactive";

    public string BillingInterval { get; set; } = string.Empty;

    public string? PaddleCustomerId { get; set; }

    public string? PaddleSubscriptionId { get; set; }

    public string? PaddleProductId { get; set; }

    public string? PaddlePriceId { get; set; }

    public DateTime? CurrentPeriodStartsAtUtc { get; set; }

    public DateTime? CurrentPeriodEndsAtUtc { get; set; }

    public bool ScheduledChange { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public bool IsActive =>
        Status.Equals(
            "active",
            StringComparison.OrdinalIgnoreCase);

    public bool IsTrialing =>
        Status.Equals(
            "trialing",
            StringComparison.OrdinalIgnoreCase);
}