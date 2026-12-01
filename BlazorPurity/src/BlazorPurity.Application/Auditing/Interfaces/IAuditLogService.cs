using BlazorPurity.Application.Auditing.DTOs;
using BlazorPurity.Application.Admin.DTOs;

namespace BlazorPurity.Application.Auditing.Interfaces;

public interface IAuditLogService
{
    Task WriteAsync(
        CreateAuditLogRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AuditLogDto>> GetLogsAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken = default);
}