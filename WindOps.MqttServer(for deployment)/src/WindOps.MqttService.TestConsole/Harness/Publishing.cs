using System.Diagnostics;
using System.Text;
using System.Text.Json;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using WindOps.MqttService.Ingestion.Abstractions;
using WindOps.MqttService.Simulator;

namespace WindOps.MqttService.TestConsole.Harness;

/// <summary>Publishes messages to the broker the same way a real turbine would, so the
/// running service receives them over MQTT (not through an in-memory shortcut).</summary>
public sealed class TestPublisher : IAsyncDisposable
{
    private static readonly SampleDataFactory Factory = new();
    private readonly IMqttClient _client;
    private readonly HarnessSettings _settings;

    private TestPublisher(IMqttClient client, HarnessSettings settings)
    {
        _client = client;
        _settings = settings;
    }

    public static async Task<TestPublisher> ConnectAsync(HarnessSettings settings, string clientId, CancellationToken ct)
    {
        var client = new MqttFactory().CreateMqttClient();
        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(settings.EffectiveHost, settings.EffectivePort)
            .WithClientId(clientId)
            .WithCleanSession();

        if (!settings.UseEmbeddedBroker && !string.IsNullOrWhiteSpace(settings.Username))
            options.WithCredentials(settings.Username, settings.Password);

        if (settings.EffectiveTls)
            options.WithTlsOptions(o => { o.UseTls(); if (settings.AllowUntrustedCertificates) o.WithCertificateValidationHandler(_ => true); });

        await client.ConnectAsync(options.Build(), ct);
        return new TestPublisher(client, settings);
    }

    public static string Topic(string imei, bool asEvent) => $"windops/devices/{imei}/{(asEvent ? "events" : "telemetry")}";

    public static string BuildPayload(int modelType, string imei, string turbine, bool asEvent, string status) =>
        asEvent
            ? JsonSerializer.Serialize(Factory.BuildEvent(modelType, imei, turbine, status))
            : JsonSerializer.Serialize(Factory.BuildTelemetry(modelType, imei, turbine, status));

    public Task PublishAsync(int modelType, string imei, string turbine, bool asEvent, string status, CancellationToken ct)
        => PublishRawAsync(Topic(imei, asEvent), BuildPayload(modelType, imei, turbine, asEvent, status),
            MqttQualityOfServiceLevel.AtLeastOnce, ct);

    public Task PublishRawAsync(string topic, string payload, MqttQualityOfServiceLevel qos, CancellationToken ct)
    {
        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(Encoding.UTF8.GetBytes(payload))
            .WithQualityOfServiceLevel(qos)
            .Build();
        return _client.PublishAsync(message, ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_client.IsConnected)
            await _client.DisconnectAsync();
        _client.Dispose();
    }
}

public sealed record LoadResult(
    int Published,
    long ProcessedTelemetry,
    double PublishSeconds,
    double ProcessSeconds,
    bool Settled)
{
    public double PublishRate => PublishSeconds > 0 ? Published / PublishSeconds : 0;
    public double ProcessRate => ProcessSeconds > 0 ? ProcessedTelemetry / ProcessSeconds : 0;
}

/// <summary>
/// Drives a burst of telemetry through the live pipeline and measures end-to-end throughput:
/// how fast messages are published, and how fast the service receives, validates, routes and
/// stores them. Devices are auto-registered so every message lands in the telemetry store.
/// </summary>
public sealed class LoadTester
{
    private readonly TestHarness _harness;
    public LoadTester(TestHarness harness) => _harness = harness;

    public async Task<LoadResult> RunAsync(int deviceCount, int messagesPerDevice, int modelType, int maxMessagesPerSecond, CancellationToken ct)
    {
        if (_harness.Registry is null)
            throw new InvalidOperationException("Start the service before running a load test.");

        deviceCount = Math.Max(1, deviceCount);
        messagesPerDevice = Math.Max(1, messagesPerDevice);
        int total = deviceCount * messagesPerDevice;

        // Pre-build one topic + payload per device and register each device.
        var topics = new string[deviceCount];
        var payloads = new string[deviceCount];
        for (int i = 0; i < deviceCount; i++)
        {
            string imei = $"99900000000{i:0000}";
            string turbine = $"LOAD{i:0000}";
            _harness.Registry.AddOrUpdate(new DeviceInfo(imei, turbine, "LoadTest", Array.Empty<string>()));
            topics[i] = TestPublisher.Topic(imei, asEvent: false);
            payloads[i] = TestPublisher.BuildPayload(modelType, imei, turbine, asEvent: false, status: "Run");
        }

        long startTelemetry = _harness.Metrics.Telemetry;

        await using var publisher = await TestPublisher.ConnectAsync(_harness.Current!, "windops-loadtester", ct);

        // Throttle only if a rate cap is set; otherwise publish as fast as possible.
        double delayPerMsgMs = maxMessagesPerSecond > 0 ? 1000.0 / maxMessagesPerSecond : 0;
        var sw = Stopwatch.StartNew();

        int sent = 0;
        for (int m = 0; m < messagesPerDevice; m++)
        {
            for (int i = 0; i < deviceCount; i++)
            {
                ct.ThrowIfCancellationRequested();
                // QoS 1 so nothing is silently dropped under burst — every published message is
                // guaranteed to reach the subscriber and be counted end-to-end.
                await publisher.PublishRawAsync(topics[i], payloads[i], MqttQualityOfServiceLevel.AtLeastOnce, ct);
                sent++;
                if (delayPerMsgMs > 0)
                    await Task.Delay(TimeSpan.FromMilliseconds(delayPerMsgMs), ct);
            }
        }
        double publishSeconds = sw.Elapsed.TotalSeconds;

        // Wait for the pipeline to finish storing everything we published (or time out).
        bool settled = false;
        var waitStart = sw.Elapsed;
        var settleTimeout = TimeSpan.FromSeconds(30);
        while (sw.Elapsed - waitStart < settleTimeout)
        {
            if (_harness.Metrics.Telemetry - startTelemetry >= total) { settled = true; break; }
            await Task.Delay(25, ct);
        }
        double processSeconds = sw.Elapsed.TotalSeconds;
        long processed = _harness.Metrics.Telemetry - startTelemetry;

        return new LoadResult(sent, processed, publishSeconds, processSeconds, settled);
    }
}
