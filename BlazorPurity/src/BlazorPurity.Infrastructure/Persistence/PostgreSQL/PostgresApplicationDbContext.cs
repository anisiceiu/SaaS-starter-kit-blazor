using BlazorPurity.Application.Auditing.Interfaces;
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
        : IdentityDbContext<ApplicationUser>, IAuditLogDbContext
    {
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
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
        }
    }

}
