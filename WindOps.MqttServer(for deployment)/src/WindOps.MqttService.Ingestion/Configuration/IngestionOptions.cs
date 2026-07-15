namespace WindOps.MqttService.Ingestion.Configuration;

/// <summary>
/// Broker connection + subscription settings (bound from appsettings "Mqtt").
/// Defaults follow the spec (Section 2): port 8883, TLS, keep-alive 60 s.
/// Development overrides (e.g. a local plain-TCP broker) belong in appsettings.
/// </summary>
public sealed class MqttOptions
{
    public const string Section = "Mqtt";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 8883;
    public bool UseTls { get; set; } = true;
    /// <summary>Accept self-signed broker certs (development only).</summary>
    public bool AllowUntrustedCertificates { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string ClientId { get; set; } = "windops-ingestion";
    public int KeepAliveSeconds { get; set; } = 60;
    public int ReconnectDelaySeconds { get; set; } = 5;

    /// <summary>Topic filters to subscribe to (spec Section 3).</summary>
    public string[] TopicFilters { get; set; } =
    {
        "windops/devices/+/telemetry",
        "windops/devices/+/events",
    };
}

/// <summary>Processing pipeline sizing (bound from "Pipeline").</summary>
public sealed class PipelineOptions
{
    public const string Section = "Pipeline";

    /// <summary>
    /// Parallel processing lanes. Messages are sharded by IMEI, so per-device ordering is
    /// always preserved regardless of this value. Raise for higher device counts.
    /// </summary>
    public int Shards { get; set; } = 4;

    /// <summary>
    /// Max messages buffered per shard before the receive side waits (backpressure).
    /// At the spec rate of 1 msg/s per device this is minutes of headroom per device.
    /// </summary>
    public int QueueCapacityPerShard { get; set; } = 5000;
}

public enum StorageBackend
{
    /// <summary>JSON Lines files — the zero-setup default for evaluation.</summary>
    File,
    /// <summary>PostgreSQL — production storage. Set the connection string under Storage:Postgres.</summary>
    Postgres,
}

/// <summary>Storage settings (bound from "Storage").</summary>
public sealed class StorageOptions
{
    public const string Section = "Storage";

    /// <summary>Which telemetry/event store to use. Dead-letter and the unregistered temp log
    /// are always files (the spec requires a temp log file for unregistered devices).</summary>
    public StorageBackend Backend { get; set; } = StorageBackend.File;

    /// <summary>Root directory for file sinks (always used for dead-letter / unregistered).</summary>
    public string DataDirectory { get; set; } = "data";

    /// <summary>Path to the JSON device registry file (IMEI -> customer/turbine/phones).</summary>
    public string RegistryFile { get; set; } = "config/devices.json";

    public PostgresOptions Postgres { get; set; } = new();
}

/// <summary>PostgreSQL settings (bound from "Storage:Postgres"). Sized for ~300 devices at
/// 1 msg/s; adjust RetentionDays to taste.</summary>
public sealed class PostgresOptions
{
    public string ConnectionString { get; set; } = "Host=localhost;Port=5432;Database=windops;Username=postgres;Password=postgres";

    /// <summary>Create the schema/tables on startup if they do not exist.</summary>
    public bool AutoCreateSchema { get; set; } = true;

    public string Schema { get; set; } = "public";
    public string TelemetryTable { get; set; } = "telemetry";
    public string EventTable { get; set; } = "events";

    /// <summary>Delete telemetry/events older than this many days (0 = keep forever).</summary>
    public int RetentionDays { get; set; } = 40;

    /// <summary>How often the retention cleanup runs.</summary>
    public int RetentionSweepHours { get; set; } = 6;
}
