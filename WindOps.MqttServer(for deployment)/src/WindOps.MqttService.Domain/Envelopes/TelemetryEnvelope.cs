using System.Text.Json.Serialization;

namespace WindOps.MqttService.Domain.Envelopes;

/// <summary>
/// The telemetry envelope published to <c>windops/devices/{imei}/telemetry</c>
/// (Embedded spec Section 4).
/// </summary>
public sealed class TelemetryEnvelope
{
    [JsonPropertyName("schema_version")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("message_type")]
    public string MessageType { get; set; } = "telemetry";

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

    /// <summary>All tags for the model type. Values are JSON numbers, strings or null.</summary>
    [JsonPropertyName("tags")]
    public Dictionary<string, object?> Tags { get; set; } = new();
}
