
using BlazorPurity.Application.Billing.DTOs;
using BlazorPurity.Application.Billing.Interfaces;
using BlazorPurity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace BlazorPurity.Infrastructure.Billing;

public sealed class PaddleWebhookService : IPaddleWebhookService
{
    private readonly IBillingDbContext _db;
    private readonly ILogger<PaddleWebhookService> _logger;

    public PaddleWebhookService(
        IBillingDbContext db,
        ILogger<PaddleWebhookService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<bool> ProcessAsync(
        PaddleWebhookRequest webhook,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(webhook.EventId))
            throw new InvalidOperationException("Missing Paddle event ID.");

        var alreadyProcessed = await _db.ProcessedWebhookEvents
            .AnyAsync(x => x.PaddleEventId == webhook.EventId,
                cancellationToken);

        if (alreadyProcessed)
        {
            _logger.LogInformation(
                "Duplicate Paddle event ignored: {EventId}",
                webhook.EventId);
            return false;
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        alreadyProcessed = await _db.ProcessedWebhookEvents
            .AnyAsync(x => x.PaddleEventId == webhook.EventId,
                cancellationToken);

        if (alreadyProcessed)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        switch (webhook.EventType)
        {
            case "transaction.completed":
                await ProcessCompletedTransactionAsync(
                    webhook, cancellationToken);
                break;

            case "subscription.created":
            case "subscription.activated":
            case "subscription.updated":
            case "subscription.past_due":
            case "subscription.paused":
            case "subscription.resumed":
            case "subscription.canceled":
                await ProcessSubscriptionAsync(
                    webhook, cancellationToken);
                break;

            default:
                _logger.LogInformation(
                    "Paddle event type {EventType} acknowledged but not handled.",
                    webhook.EventType);
                break;
        }

        _db.ProcessedWebhookEvents.Add(new ProcessedWebhookEvent
        {
            PaddleEventId = webhook.EventId,
            EventType = webhook.EventType,
            OccurredAtUtc = webhook.OccurredAt.UtcDateTime,
            ProcessedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Paddle event processed successfully: {EventId}, {EventType}",
            webhook.EventId,
            webhook.EventType);

        return true;
    }

    // ==========================================
    // TRANSACTION PROCESSING
    // ==========================================


    private async Task ProcessCompletedTransactionAsync(
        PaddleWebhookRequest webhook,
        CancellationToken cancellationToken)
    {
        var data = webhook.Data;

        // 1. Get Paddle transaction ID
        var paddleTransactionId = GetString(data, "id");

        if (string.IsNullOrWhiteSpace(paddleTransactionId))
        {
            throw new InvalidOperationException(
                "Paddle transaction ID is missing.");
        }

        // 2. Check duplicate transaction
        var existingTransaction =
            await _db.BillingTransactions.AnyAsync(
                x => x.PaddleTransactionId == paddleTransactionId,
                cancellationToken);

        if (existingTransaction)
        {
            _logger.LogInformation(
                "Paddle transaction already exists: {TransactionId}",
                paddleTransactionId);

            return;
        }

        // 3. Get application user ID
        var customData = GetProperty(data, "custom_data");
        var userId = GetString(customData, "app_user_id");

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException(
                "app_user_id is missing from transaction custom_data.");
        }

        // 4. Get transaction information
        var status = GetString(data, "status") ?? "completed";

        var currencyCode =
            GetString(data, "currency_code") ?? "USD";

        // 5. Read Paddle transaction total
        var details = GetProperty(data, "details");
        var totals = GetProperty(details, "totals");

        var totalAmountText = GetString(totals, "total");

        // Paddle returns this amount in minor units.
        // Example: USD 5.00 = "500"
        var totalAmountMinorUnits =
            ParsePaddleMinorUnits(totalAmountText);

        // 6. Create billing transaction
        var billingTransaction = new BillingTransaction
        {
            UserId = userId,

            PaddleTransactionId = paddleTransactionId,

            PaddleSubscriptionId =
                GetString(data, "subscription_id"),

            Status = status,

            CurrencyCode = currencyCode,

            TotalAmountMinorUnits = totalAmountMinorUnits,

            CompletedAtUtc = webhook.OccurredAt.UtcDateTime,

            CreatedAtUtc = DateTime.UtcNow
        };

        // 7. Add transaction to database
        _db.BillingTransactions.Add(billingTransaction);

        _logger.LogInformation(
            "Billing transaction prepared. " +
            "TransactionId: {TransactionId}, " +
            "Amount: {Amount}, Currency: {Currency}",
            paddleTransactionId,
            totalAmountMinorUnits,
            currencyCode);
    }


    // ==========================================
    // SUBSCRIPTION PROCESSING
    // ==========================================

    private async Task ProcessSubscriptionAsync(
        PaddleWebhookRequest webhook,
        CancellationToken cancellationToken)
    {
        var data = webhook.Data;

        var paddleSubscriptionId = GetString(data, "id");

        if (string.IsNullOrWhiteSpace(paddleSubscriptionId))
            throw new InvalidOperationException(
                "Paddle subscription ID is missing.");

        var eventTime = webhook.OccurredAt.UtcDateTime;

        var subscription = await _db.Subscriptions
            .FirstOrDefaultAsync(
                x => x.PaddleSubscriptionId == paddleSubscriptionId,
                cancellationToken);

        // Do not allow older events to overwrite newer state.
        if (subscription?.LastEventOccurredAtUtc is DateTime lastEvent &&
            eventTime <= lastEvent)
        {
            _logger.LogInformation(
                "Stale subscription event ignored. SubscriptionId: {SubscriptionId}",
                paddleSubscriptionId);
            return;
        }

        var customData = GetProperty(data, "custom_data");

        var userId = GetString(customData, "app_user_id");

        if (subscription == null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException(
                    "Cannot create subscription: app_user_id is missing.");

            subscription = new Subscription
            {
                UserId = userId,
                PaddleSubscriptionId = paddleSubscriptionId,
                CreatedAtUtc = DateTime.UtcNow
            };

            _db.Subscriptions.Add(subscription);
        }
        else if (!string.IsNullOrWhiteSpace(userId) &&
                 subscription.UserId != userId)
        {
            throw new InvalidOperationException(
                "Paddle subscription user does not match the existing record.");
        }

        var customerId = GetString(data, "customer_id");
        if (!string.IsNullOrWhiteSpace(customerId))
            subscription.PaddleCustomerId = customerId;

        var status = GetString(data, "status");

        if (!string.IsNullOrWhiteSpace(status))
        {
            subscription.Status = status;
        }
        else
        {
            subscription.Status = webhook.EventType switch
            {
                "subscription.activated" => "active",
                "subscription.past_due" => "past_due",
                "subscription.paused" => "paused",
                "subscription.resumed" => "active",
                "subscription.canceled" => "canceled",
                _ => subscription.Status
            };
        }

        // Plan metadata from Paddle custom_data.
        var planCode = GetString(customData, "plan_code");

        if (!string.IsNullOrWhiteSpace(planCode))
            subscription.PlanCode = planCode;

        // First subscription item and its price.
        var items = GetProperty(data, "items");

        if (items.ValueKind == JsonValueKind.Array &&
            items.GetArrayLength() > 0)
        {
            var firstItem = items[0];
            var price = GetProperty(firstItem, "price");

            var priceId = GetString(price, "id");
            var productId = GetString(price, "product_id");

            if (!string.IsNullOrWhiteSpace(priceId))
                subscription.PaddlePriceId = priceId;

            if (!string.IsNullOrWhiteSpace(productId))
                subscription.PaddleProductId = productId;
        }

        // Billing period.
        var billingPeriod = GetProperty(
            data, "current_billing_period");

        subscription.CurrentPeriodStartsAtUtc =
            GetDateTimeUtc(billingPeriod, "starts_at");

        subscription.CurrentPeriodEndsAtUtc =
            GetDateTimeUtc(billingPeriod, "ends_at");

        // Scheduled cancellation or other scheduled change.
        var scheduledChange = GetProperty(data, "scheduled_change");

        subscription.ScheduledChange =
            scheduledChange.ValueKind == JsonValueKind.Object;

        subscription.LastEventOccurredAtUtc = eventTime;
        subscription.UpdatedAtUtc = DateTime.UtcNow;

        _logger.LogInformation(
            "Subscription updated. SubscriptionId: {SubscriptionId}, Status: {Status}, UserId: {UserId}",
            paddleSubscriptionId,
            subscription.Status,
            subscription.UserId);
    }

    // ==========================================
    // JSON HELPERS
    // ==========================================

    private static JsonElement GetProperty(
        JsonElement element,
        string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(propertyName, out var value))
            return value;

        return default;
    }

    private static string? GetString(
        JsonElement element,
        string propertyName)
    {
        var value = GetProperty(element, propertyName);

        return value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static DateTime? GetDateTimeUtc(
        JsonElement element,
        string propertyName)
    {
        var value = GetString(element, propertyName);

        if (DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out var result))
        {
            return result.UtcDateTime;
        }

        return null;
    }


    private static long ParsePaddleMinorUnits(string amount)
    {
        if (!long.TryParse(
            amount,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var minorUnits))
        {
            throw new InvalidOperationException(
                "Paddle transaction amount is invalid.");
        }

        return minorUnits;
    }

}
