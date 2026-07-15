namespace WindOps.MqttService.Ingestion.Forwarding;

/// <summary>
/// Downstream fan-out settings (bound from "Forwarding"). Each validated telemetry message from
/// a registered device can be republished to one or more independent MQTT servers at the same
/// time — e.g. the customer cloud monitor (full payload) and the SLDC government telemetry
/// server (a reduced set of tags), each on its own broker, credentials, topic and rate.
/// </summary>
public sealed class ForwardingOptions
{
    public const string Section = "Forwarding";

    /// <summary>Master switch. When false the service only ingests/stores (no republishing).</summary>
    public bool Enabled { get; set; }

    /// <summary>The downstream servers to forward to concurrently.</summary>
    public List<ForwardTargetOptions> Targets { get; set; } = new();
}

/// <summary>One downstream server. Two of these give the client the "push to 2 servers at a
/// time" behaviour, each with its own IP, and optionally a different tag subset and rate.</summary>
public sealed class ForwardTargetOptions
{
    /// <summary>Label used in logs and the default client id (e.g. "Cloud", "SLDC").</summary>
    public string Name { get; set; } = "target";

    public bool Enabled { get; set; } = true;

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 8883;
    public bool UseTls { get; set; } = true;
    /// <summary>Accept a self-signed downstream broker certificate (pilot/lab only).</summary>
    public bool AllowUntrustedCertificates { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    /// <summary>MQTT client id for this forward connection. Defaults to "windops-fwd-{Name}".</summary>
    public string? ClientId { get; set; }
    public int KeepAliveSeconds { get; set; } = 60;
    public int ReconnectDelaySeconds { get; set; } = 5;

    /// <summary>Downstream topic. <c>{imei}</c> is substituted with the device IMEI.</summary>
    public string TopicTemplate { get; set; } = "windops/devices/{imei}/telemetry";

    /// <summary>
    /// Minimum seconds between forwards per device (the client asked for a 2–4 s cadence, versus
    /// the device's 1 msg/s). Extra messages inside the window are skipped for this target.
    /// 0 forwards every message.
    /// </summary>
    public double MinIntervalSeconds { get; set; } = 3;

    /// <summary>
    /// Tags to include in the forwarded payload. Empty = forward the full message unchanged
    /// (customer cloud). A list (e.g. the 10 SLDC tags) keeps only those tags; the envelope
    /// fields (device_id, model_type, timestamp, …) are always preserved.
    /// </summary>
    public List<string> Tags { get; set; } = new();
}
