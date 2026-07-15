using System.Text.Json.Serialization;

namespace WindOps.MqttService.Domain.Envelopes;

/// <summary>
/// The <c>timestamp</c> object on every envelope. <c>utc</c> is authoritative;
/// device_date / device_time are the raw firmware-local strings and are optional.
/// </summary>
public sealed class DeviceTimestamp
{
    [JsonPropertyName("utc")]
    public string Utc { get; set; } = string.Empty;

    [JsonPropertyName("device_date")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DeviceDate { get; set; }

    [JsonPropertyName("device_time")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DeviceTime { get; set; }
}
