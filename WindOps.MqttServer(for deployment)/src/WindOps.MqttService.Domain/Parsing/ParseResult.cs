namespace WindOps.MqttService.Domain.Parsing;

/// <summary>
/// The outcome of parsing/validating one MQTT payload. Errors mean the message is not
/// spec-compliant and should be rejected/dead-lettered; warnings are tolerated deviations.
/// </summary>
public sealed class ParseResult
{
    public bool IsValid => Errors.Count == 0;

    public List<string> Errors { get; } = new();
    public List<string> Warnings { get; } = new();

    /// <summary>"telemetry" or "event" when readable.</summary>
    public string? MessageType { get; set; }
    public int ModelType { get; set; }
    public string? ProjectVersion { get; set; }
    public string? DeviceId { get; set; }
    public string? TurbineId { get; set; }

    /// <summary>Resolved variant name (e.g. "M2") when the payload matched a known layout.</summary>
    public string? VariantName { get; set; }

    /// <summary>The Status / tag_status value, used for event and status-change detection.</summary>
    public string? Status { get; set; }

    /// <summary>The canonical device time from timestamp.utc (spec: ISO-8601 UTC), if present.</summary>
    public DateTimeOffset? DeviceUtc { get; set; }

    public ParseResult AddError(string message) { Errors.Add(message); return this; }
    public ParseResult AddWarning(string message) { Warnings.Add(message); return this; }

    public override string ToString() =>
        $"{(IsValid ? "VALID" : "INVALID")} [{MessageType} type={ModelType} dev={DeviceId}] " +
        $"errors={Errors.Count} warnings={Warnings.Count}";
}
