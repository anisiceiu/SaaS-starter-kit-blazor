namespace BlazorPurity.Application.Billing.DTOs;

public sealed class BillingTransactionDto
{
    public long Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string PaddleTransactionId { get; set; } = string.Empty;

    public string? PaddleSubscriptionId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string CurrencyCode { get; set; } = "USD";

    // Amount stored in minor units.
    // Example: 1000 = $10.00
    public long TotalAmountMinorUnits { get; set; }

    public decimal TotalAmount =>
        TotalAmountMinorUnits / 100m;

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string FormattedAmount =>
        $"{CurrencyCode} {TotalAmount:N2}";
}