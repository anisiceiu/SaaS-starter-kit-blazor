
using BlazorPurity.Application.Billing;
using BlazorPurity.Application.Billing.DTOs;
using BlazorPurity.Application.Billing.Interfaces;
using BlazorPurity.Infrastructure.Billing.Paddle;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BlazorPurity.Infrastructure.Billing;

public sealed class BillingService : IBillingService
{
    private readonly IBillingDbContext _db;
    private readonly PaddleOptions _options;
    private readonly IPaddleCustomerPortalService _portalService;

    public BillingService(
        IBillingDbContext db,
        IOptions<PaddleOptions> options,
        IPaddleCustomerPortalService portalService)
    {
        _db = db;
        _options = options.Value;
        _portalService = portalService;
    }

    public async Task<BillingOverviewDto> GetOverviewAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var subscriptions = await _db.Subscriptions
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var result = subscriptions.Select(subscription =>
        {
            var billingInterval = GetBillingInterval(
                subscription.PlanCode,
                subscription.PaddlePriceId);

            return new SubscriptionDto
            {
                PlanCode = subscription.PlanCode,
                Status = subscription.Status,
                BillingInterval = billingInterval,
                PaddleSubscriptionId =
                    subscription.PaddleSubscriptionId,
                CurrentPeriodStartsAtUtc =
                    subscription.CurrentPeriodStartsAtUtc,
                CurrentPeriodEndsAtUtc =
                    subscription.CurrentPeriodEndsAtUtc,
                ScheduledChange = subscription.ScheduledChange
            };
        }).ToList();

        return new BillingOverviewDto
        {
            Subscriptions = result
        };
    }

    public async Task<IReadOnlyList<BillingTransactionDto>>
        GetBillingHistoryAsync(
            string userId,
            CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException(
                "User ID is required.", nameof(userId));

        var transactions = await _db.BillingTransactions
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CompletedAtUtc ?? x.CreatedAtUtc)
            .Select(x => new BillingTransactionDto
            {
                PaddleTransactionId = x.PaddleTransactionId,
                PaddleSubscriptionId = x.PaddleSubscriptionId,
                Status = x.Status,
                CurrencyCode = x.CurrencyCode,
                TotalAmountMinorUnits = x.TotalAmountMinorUnits,
                CompletedAtUtc = x.CompletedAtUtc,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return transactions;
    }

    public async Task<string> CreateCustomerPortalSessionAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException(
                "User ID is required.", nameof(userId));

        return await _portalService.CreateSessionAsync(
            userId,
            cancellationToken);
    }

    private string GetBillingInterval(
        string planCode,
        string priceId)
    {
        if (!_options.Plans.TryGetValue(planCode, out var plan))
            return "Unknown";

        if (string.Equals(
            plan.MonthlyPriceId,
            priceId,
            StringComparison.OrdinalIgnoreCase))
            return "Monthly";

        if (string.Equals(
            plan.YearlyPriceId,
            priceId,
            StringComparison.OrdinalIgnoreCase))
            return "Yearly";

        return "Unknown";
    }
}
