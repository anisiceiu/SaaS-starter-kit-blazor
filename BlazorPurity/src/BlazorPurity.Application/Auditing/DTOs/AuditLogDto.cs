namespace BlazorPurity.Application.Auditing.DTOs;

public sealed class AuditLogDto
{
    public long Id { get; set; }

    public string? ActorUserId { get; set; }
    public string? ActorEmail { get; set; }

    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }

    public string Description { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;

    public string? IpAddress { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}