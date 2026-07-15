using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Extensions.ManagedClient;
using MQTTnet.Protocol;

namespace WindOps.MqttService.Ingestion.Forwarding;

/// <summary>
/// Forwards each registered device's telemetry to every configured downstream server at the
/// same time (customer cloud + SLDC government telemetry). Each target owns an independent
/// managed MQTT connection (its own IP, TLS, credentials, auto-reconnect), its own per-device
/// rate limit, and its own tag projection — so one server can get the full payload while another
/// gets only 10 tags, both at a 2–4 s cadence, without either affecting the other or the
/// ingestion path.
/// </summary>
public sealed class MqttTelemetryForwarder : ITelemetryForwarder, IHostedService
{
    private readonly IReadOnlyList<ForwardTarget> _targets;
    private readonly ILogger<MqttTelemetryForwarder> _logger;

    public MqttTelemetryForwarder(IOptions<ForwardingOptions> options, ILoggerFactory loggerFactory)
    {
        _logger = loggerFactory.CreateLogger<MqttTelemetryForwarder>();
        _targets = options.Value.Targets
            .Where(t => t.Enabled)
            .Select(t => new ForwardTarget(t, loggerFactory.CreateLogger<ForwardTarget>()))
            .ToList();
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var target in _targets)
            await target.StartAsync();

        _logger.LogInformation("Telemetry forwarding started for {Count} target(s): {Names}.",
            _targets.Count, string.Join(", ", _targets.Select(t => t.Describe())));
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var target in _targets)
            await target.StopAsync();
    }

    public Task ForwardAsync(ForwardMessage message, CancellationToken ct)
    {
        if (_targets.Count == 0) return Task.CompletedTask;

        // Fan out to all downstream servers at the same time.
        var tasks = new Task[_targets.Count];
        for (int i = 0; i < _targets.Count; i++)
            tasks[i] = _targets[i].TryForwardAsync(message, ct);
        return Task.WhenAll(tasks);
    }
}

/// <summary>A single downstream server connection with rate limiting and tag projection.</summary>
internal sealed class ForwardTarget
{
    private readonly ForwardTargetOptions _options;
    private readonly ILogger<ForwardTarget> _logger;
    private readonly IManagedMqttClient _client;
    private readonly ConcurrentDictionary<string, long> _lastSentTicks = new(StringComparer.Ordinal);
    private readonly long _minIntervalTicks;
    private readonly string[]? _tagFilter;

    public ForwardTarget(ForwardTargetOptions options, ILogger<ForwardTarget> logger)
    {
        _options = options;
        _logger = logger;
        _client = new MqttFactory().CreateManagedMqttClient();
        _minIntervalTicks = (long)(Math.Max(0, options.MinIntervalSeconds) * TimeSpan.TicksPerSecond);
        _tagFilter = options.Tags is { Count: > 0 } ? options.Tags.ToArray() : null;
    }

    public string Describe() =>
        $"{_options.Name} -> {_options.Host}:{_options.Port} " +
        $"({(_tagFilter is null ? "full" : $"{_tagFilter.Length} tags")}, >= {_options.MinIntervalSeconds}s)";

    public Task StartAsync() => _client.StartAsync(BuildOptions());

    public async Task StopAsync()
    {
        await _client.StopAsync();
        _client.Dispose();
    }

    public async Task TryForwardAsync(ForwardMessage message, CancellationToken ct)
    {
        if (!ShouldSend(message.Imei)) return;

        try
        {
            byte[] payload = TelemetryProjector.Project(message.RawJson, _tagFilter);
            string topic = _options.TopicTemplate.Replace("{imei}", message.Imei);

            var mqtt = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(payload)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();

            // Managed client buffers and delivers with auto-reconnect, so this returns quickly
            // and never blocks the ingestion pipeline even if the downstream server is briefly down.
            await _client.EnqueueAsync(mqtt);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to forward telemetry for {Imei} to target {Name}.", message.Imei, _options.Name);
        }
    }

    /// <summary>Rate limit per device: send only if the min interval has elapsed since the last send.</summary>
    private bool ShouldSend(string imei)
    {
        if (_minIntervalTicks <= 0) return true;

        long now = DateTime.UtcNow.Ticks;
        bool send = false;
        _lastSentTicks.AddOrUpdate(imei,
            _ => { send = true; return now; },
            (_, last) =>
            {
                if (now - last >= _minIntervalTicks) { send = true; return now; }
                return last;
            });
        return send;
    }

    private ManagedMqttClientOptions BuildOptions()
    {
        var clientBuilder = new MqttClientOptionsBuilder()
            .WithTcpServer(_options.Host, _options.Port)
            .WithClientId(string.IsNullOrWhiteSpace(_options.ClientId) ? $"windops-fwd-{_options.Name}" : _options.ClientId)
            .WithKeepAlivePeriod(TimeSpan.FromSeconds(_options.KeepAliveSeconds))
            .WithCleanSession();

        if (!string.IsNullOrEmpty(_options.Username))
            clientBuilder.WithCredentials(_options.Username, _options.Password);

        if (_options.UseTls)
        {
            clientBuilder.WithTlsOptions(o =>
            {
                o.UseTls();
                if (_options.AllowUntrustedCertificates)
                    o.WithCertificateValidationHandler(_ => true);
            });
        }

        return new ManagedMqttClientOptionsBuilder()
            .WithClientOptions(clientBuilder.Build())
            .WithAutoReconnectDelay(TimeSpan.FromSeconds(_options.ReconnectDelaySeconds))
            .Build();
    }
}
