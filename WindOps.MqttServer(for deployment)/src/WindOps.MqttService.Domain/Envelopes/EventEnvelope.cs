using System.Text.Json.Serialization;

namespace WindOps.MqttService.Domain.Envelopes;

/// <summary>
/// The event/alarm envelope published to <c>windops/devices/{imei}/events</c> on status
/// change or fault (Embedded spec Section 5 / Type 11 spec Section 4).
/// </summary>
public sealed class EventEnvelope
{
    [JsonPropertyName("schema_version")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("message_type")]
    public string MessageType { get; set; } = "event";

    [JsonPropertyName("model_type")]
    public int ModelType { get; set; }

    [JsonPropertyName("project_version")]
    public string ProjectVersion { get; set; } = string.Empty;

    [JsonPropertyName("device_id")]
    public string DeviceId { get; set; } = string.Empty;

    [JsonPropertyName("turbine_id")]
    public string TurbineId { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public DeviceTimestamp Timestamp { get; set; } = new();

    /// <summary>Event fields: Message_ID, Status, Date, Time, etc. (see spec Section 5).</summary>
    [JsonPropertyName("event")]
    public Dictionary<string, object?> Event { get; set; } = new();
}
