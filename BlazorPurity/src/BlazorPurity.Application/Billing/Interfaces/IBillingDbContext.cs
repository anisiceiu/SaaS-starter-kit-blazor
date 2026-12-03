

using BlazorPurity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace BlazorPurity.Application.Billing.Interfaces;

public interface IBillingDbContext
{
    DatabaseFacade Database { get; }

    DbSet<Subscription> Subscriptions { get; }

    DbSet<BillingTransaction> BillingTransactions { get; }

    DbSet<ProcessedWebhookEvent> ProcessedWebhookEvents { get; }

    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
