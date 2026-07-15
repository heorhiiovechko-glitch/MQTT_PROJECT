namespace WindOps.MqttService.Ingestion.Forwarding;

/// <summary>A validated telemetry message ready to be republished downstream.</summary>
public readonly record struct ForwardMessage(string Imei, string RawJson);

/// <summary>Republishes registered-device telemetry to the configured downstream servers.</summary>
public interface ITelemetryForwarder
{
    Task ForwardAsync(ForwardMessage message, CancellationToken ct);
}

/// <summary>Used when forwarding is disabled — does nothing, so the pipeline is unchanged.</summary>
public sealed class NullTelemetryForwarder : ITelemetryForwarder
{
    public Task ForwardAsync(ForwardMessage message, CancellationToken ct) => Task.CompletedTask;
}
