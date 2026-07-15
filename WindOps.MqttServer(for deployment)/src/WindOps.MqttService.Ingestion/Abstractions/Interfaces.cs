namespace WindOps.MqttService.Ingestion.Abstractions;

/// <summary>Stores validated telemetry (PostgreSQL in production; file sink for now).</summary>
public interface ITelemetrySink
{
    Task StoreAsync(TelemetryRecord record, CancellationToken ct);
}

/// <summary>Stores validated events/alarms.</summary>
public interface IEventSink
{
    Task StoreAsync(DeviceEventRecord record, CancellationToken ct);
}

/// <summary>Captures payloads that failed validation, so nothing is silently dropped.</summary>
public interface IDeadLetterSink
{
    Task WriteAsync(string topic, string rawPayload, IReadOnlyList<string> errors, CancellationToken ct);
}

/// <summary>Records telemetry from IMEIs that are not registered (temp log only — no DB insert).</summary>
public interface IUnregisteredDeviceLog
{
    Task WriteAsync(string imei, string topic, string rawPayload, CancellationToken ct);
}

/// <summary>Resolves whether an IMEI is registered and its customer/alert details.</summary>
public interface IDeviceRegistry
{
    bool IsRegistered(string imei);
    DeviceInfo? Find(string imei);
}

/// <summary>Sends an SMS alert (real gateway in production; logging stub for now).</summary>
public interface ISmsSender
{
    Task SendAsync(string phoneNumber, string message, CancellationToken ct);
}
