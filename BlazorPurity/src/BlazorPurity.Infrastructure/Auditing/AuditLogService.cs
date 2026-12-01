using BlazorPurity.Application.Admin.DTOs;
using BlazorPurity.Application.Auditing.DTOs;
using BlazorPurity.Application.Auditing.Interfaces;
using BlazorPurity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BlazorPurity.Infrastructure.Auditing;

public sealed class AuditLogService(
    IAuditLogDbContext dbContext) : IAuditLogService
{
    public async Task WriteAsync(
        CreateAuditLogRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Action) ||
            string.IsNullOrWhiteSpace(request.EntityType))
        {
            throw new ArgumentException("Action and EntityType are required.");
        }

        var log = new AuditLog
        {
            ActorUserId = request.ActorUserId,
            ActorEmail = request.ActorEmail,

            Action = request.Action.Trim(),
            EntityType = request.EntityType.Trim(),
            EntityId = request.EntityId,

            Description = request.Description,
            Outcome = request.Outcome,

            IpAddress = request.IpAddress,
            UserAgent = request.UserAgent,

            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.AuditLogs.Add(log);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<AuditLogDto>> GetLogsAsync(
        AuditLogQuery request,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var query = dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim();

            query = query.Where(x =>
                (x.ActorEmail != null && x.ActorEmail.Contains(search)) ||
                x.Description.Contains(search) ||
                x.Action.Contains(search) ||
                x.EntityType.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(request.Action))
        {
            query = query.Where(x => x.Action == request.Action);
        }

        if (!string.IsNullOrWhiteSpace(request.Outcome))
        {
            query = query.Where(x => x.Outcome == request.Outcome);
        }

        if (request.FromUtc.HasValue)
        {
            query = query.Where(x =>
                x.CreatedAtUtc >= request.FromUtc.Value);
        }

        if (request.ToUtc.HasValue)
        {
            query = query.Where(x =>
                x.CreatedAtUtc <= request.ToUtc.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new AuditLogDto
            {
                Id = x.Id,
                ActorUserId = x.ActorUserId,
                ActorEmail = x.ActorEmail,
                Action = x.Action,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                Description = x.Description,
                Outcome = x.Outcome,
                IpAddress = x.IpAddress,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}