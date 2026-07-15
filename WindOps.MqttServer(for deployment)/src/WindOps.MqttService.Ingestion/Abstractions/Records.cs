namespace WindOps.MqttService.Ingestion.Abstractions;

/// <summary>A validated telemetry message ready for storage.</summary>
public sealed record TelemetryRecord(
    string Imei,
    int ModelType,
    string? ProjectVersion,
    string? TurbineId,
    string? Status,
    DateTimeOffset DeviceUtc,
    DateTimeOffset ReceivedUtc,
    string RawJson);

/// <summary>A validated event/alarm message ready for storage.</summary>
public sealed record DeviceEventRecord(
    string Imei,
    int ModelType,
    string? Status,
    DateTimeOffset DeviceUtc,
    DateTimeOffset ReceivedUtc,
    string RawJson);

/// <summary>Registration details for a known device.</summary>
public sealed record DeviceInfo(
    string Imei,
    string? TurbineId,
    string? CustomerName,
    IReadOnlyList<string> AlertPhones);
