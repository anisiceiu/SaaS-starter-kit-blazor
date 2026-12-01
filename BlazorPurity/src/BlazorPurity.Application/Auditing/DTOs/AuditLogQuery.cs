namespace BlazorPurity.Application.Auditing.DTOs;

public sealed class AuditLogQuery
{
    public string? SearchTerm { get; set; }
    public string? Action { get; set; }
    public string? Outcome { get; set; }

    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}