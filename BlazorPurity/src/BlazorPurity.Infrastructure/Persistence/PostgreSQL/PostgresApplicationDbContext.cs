using BlazorPurity.Application.Auditing.Interfaces;
using BlazorPurity.Application.Billing.Interfaces;
using BlazorPurity.Domain.Entities;
using BlazorPurity.Infrastructure.Identity;
using global::BlazorPurity.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace BlazorPurity.Infrastructure.Persistence.PostgreSQL
{

    

    public class PostgresApplicationDbContext
        : IdentityDbContext<ApplicationUser>, IAuditLogDbContext, IBillingDbContext
    {

        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        public DbSet<Subscription> Subscriptions => Set<Subscription>();

        public DbSet<BillingTransaction> BillingTransactions
            => Set<BillingTransaction>();

        public DbSet<ProcessedWebhookEvent> ProcessedWebhookEvents
            => Set<ProcessedWebhookEvent>();
        public PostgresApplicationDbContext(
            DbContextOptions<PostgresApplicationDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            ConfigureIdentity(builder);
        }

        private static void ConfigureIdentity(ModelBuilder builder)
        {
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(x => x.FullName)
                    .HasMaxLength(150);

                entity.Property(x => x.CreatedAtUtc)
                    .IsRequired();

                entity.Property(x => x.IsActive)
                    .HasDefaultValue(true);
            });

            builder.Entity<Subscription>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => x.PaddleSubscriptionId)
                    .IsUnique();

                entity.HasIndex(x => x.UserId);

                entity.Property(x => x.UserId)
                    .HasMaxLength(450);

                entity.Property(x => x.Status)
                    .HasMaxLength(30);

                entity.Property(x => x.PlanCode)
                    .HasMaxLength(50);
            });

            builder.Entity<BillingTransaction>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => x.PaddleTransactionId)
                    .IsUnique();

                entity.Property(x => x.CurrencyCode)
                    .HasMaxLength(3);
            });

            builder.Entity<ProcessedWebhookEvent>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => x.PaddleEventId)
                    .IsUnique();
            });
        }
    }

}
