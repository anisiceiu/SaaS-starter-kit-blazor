
namespace BlazorPurity.Application.Billing.DTOs;

public sealed class BillingOverviewDto
{
    public IReadOnlyList<SubscriptionDto> Subscriptions { get; set; }
        = Array.Empty<SubscriptionDto>();
}

