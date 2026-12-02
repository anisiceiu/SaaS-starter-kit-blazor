
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlazorPurity.Application.Billing.DTOs;

public sealed class PaddleWebhookRequest
{
    [JsonPropertyName("event_id")]
    public string EventId { get; set; } = string.Empty;

    [JsonPropertyName("event_type")]
    public string EventType { get; set; } = string.Empty;

    [JsonPropertyName("occurred_at")]
    public DateTimeOffset OccurredAt { get; set; }

    [JsonPropertyName("data")]
    public JsonElement Data { get; set; }

    [JsonPropertyName("notification_id")]
    public string NotificationId { get; set; } = string.Empty;
}
