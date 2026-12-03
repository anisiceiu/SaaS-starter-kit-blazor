
using BlazorPurity.Application.Billing;
using BlazorPurity.Application.Billing.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BlazorPurity.Infrastructure.Billing;

public sealed class SubscriptionAccessService
    : ISubscriptionAccessService
{
    private readonly IBillingDbContext _db;

    public SubscriptionAccessService(IBillingDbContext db)
    {
        _db = db;
    }

    public async Task<bool> HasAccessAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return false;

        var now = DateTime.UtcNow;

        return await _db.Subscriptions
            .AsNoTracking()
            .AnyAsync(subscription =>
                subscription.UserId == userId &&

                (
                    subscription.Status == "active" ||
                    subscription.Status == "trialing"
                ) &&

                subscription.CurrentPeriodEndsAtUtc != null &&
                subscription.CurrentPeriodEndsAtUtc > now,

                cancellationToken);
    }
}
