using WindOps.MqttService.Ingestion.Abstractions;

namespace WindOps.MqttService.TestConsole.Harness;

/// <summary>Everything the UI collects from its input fields, in one place. Mirrors the
/// sections of the production appsettings.json so what you test here is what ships.</summary>
public sealed class HarnessSettings
{
    // Broker
    public bool UseEmbeddedBroker { get; set; } = true;
    public int EmbeddedBrokerPort { get; set; } = 1883;
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1883;
    public bool UseTls { get; set; }
    public bool AllowUntrustedCertificates { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string ClientId { get; set; } = "windops-ingestion";

    // Pipeline
    public int Shards { get; set; } = 4;
    public int QueueCapacityPerShard { get; set; } = 5000;

    // Storage
    public string StorageBackend { get; set; } = "File"; // File | Postgres
    public string DataDirectory { get; set; } = "data";
    public string PostgresConnectionString { get; set; } =
        "Host=localhost;Port=5432;Database=windops;Username=postgres;Password=postgres";
    public bool PostgresAutoCreateSchema { get; set; } = true;
    public int PostgresRetentionDays { get; set; } = 40;

    // SMS
    public string SmsProvider { get; set; } = "Logging"; // Logging | Http
    public string SmsUrlTemplate { get; set; } = "";
    public string SmsMethod { get; set; } = "GET";
    public string? SmsAuthorizationHeader { get; set; }

    // License
    public bool LicenseEnabled { get; set; }
    public string? LicenseKey { get; set; }
    public string LicenseSecret { get; set; } = "WINDOPS";

    // Registered devices
    public List<DeviceInfo> Devices { get; set; } = new();

    /// <summary>The host the service (and test publisher) actually connect to.</summary>
    public string EffectiveHost => UseEmbeddedBroker ? "localhost" : Host;
    public int EffectivePort => UseEmbeddedBroker ? EmbeddedBrokerPort : Port;
    public bool EffectiveTls => !UseEmbeddedBroker && UseTls;
}
