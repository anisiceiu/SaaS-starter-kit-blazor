namespace BlazorPurity.Application.Auditing.DTOs;

public sealed class CreateAuditLogRequest
{
    public string? ActorUserId { get; set; }
    public string? ActorEmail { get; set; }

    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;

    public string? EntityId { get; set; }

    public string Description { get; set; } = string.Empty;

    public string Outcome { get; set; } = "Success";

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}