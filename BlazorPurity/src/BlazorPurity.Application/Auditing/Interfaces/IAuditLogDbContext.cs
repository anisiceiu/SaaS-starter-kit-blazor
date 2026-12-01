using BlazorPurity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BlazorPurity.Application.Auditing.Interfaces;

public interface IAuditLogDbContext
{
    DbSet<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);
}