namespace BlazorPurity.Domain.Entities;

public sealed class AuditLog
{
    public long Id { get; set; }

    // User who performed the action.
    public string? ActorUserId { get; set; }
    public string? ActorEmail { get; set; }

    // LoginSucceeded, UserDeactivated, RoleCreated, etc.
    public string Action { get; set; } = string.Empty;

    // User, Role, Authentication, System, etc.
    public string EntityType { get; set; } = string.Empty;

    public string? EntityId { get; set; }

    public string Description { get; set; } = string.Empty;

    // Success or Failure.
    public string Outcome { get; set; } = "Success";

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}