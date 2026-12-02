namespace BlazorPurity.Domain.Entities;

public sealed class BillingTransaction
{
    public long Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string PaddleTransactionId { get; set; } = string.Empty;

    public string? PaddleSubscriptionId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string CurrencyCode { get; set; } = string.Empty;

    public long TotalAmountMinorUnits { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}