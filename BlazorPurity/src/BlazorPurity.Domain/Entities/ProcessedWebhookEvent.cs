namespace BlazorPurity.Domain.Entities;

public sealed class ProcessedWebhookEvent
{
    public long Id { get; set; }

    public string PaddleEventId { get; set; } = string.Empty;

    public string EventType { get; set; } = string.Empty;

    public DateTime OccurredAtUtc { get; set; }

    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
}