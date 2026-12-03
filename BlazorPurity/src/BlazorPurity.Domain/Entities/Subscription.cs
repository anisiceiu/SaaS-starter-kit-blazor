namespace BlazorPurity.Domain.Entities;

public sealed class Subscription
{
    public long Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string PaddleCustomerId { get; set; } = string.Empty;
    public string PaddleSubscriptionId { get; set; } = string.Empty;

    public string PaddleProductId { get; set; } = string.Empty;
    public string PaddlePriceId { get; set; } = string.Empty;

    public string PlanCode { get; set; } = string.Empty;

    public string Status { get; set; } = "inactive";

    public DateTime? CurrentPeriodStartsAtUtc { get; set; }
    public DateTime? CurrentPeriodEndsAtUtc { get; set; }

    public bool ScheduledChange { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastEventOccurredAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    
}