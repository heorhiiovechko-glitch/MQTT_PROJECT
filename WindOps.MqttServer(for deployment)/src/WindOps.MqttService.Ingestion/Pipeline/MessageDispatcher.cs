using System.Text;
using Microsoft.Extensions.Logging;
using WindOps.MqttService.Domain.Parsing;
using WindOps.MqttService.Ingestion.Abstractions;
using WindOps.MqttService.Ingestion.Forwarding;

namespace WindOps.MqttService.Ingestion.Pipeline;

/// <summary>
/// The heart of the service: routes every received payload per the spec's server-side
/// behaviour table (Embedded spec Section 10 / Type 11 spec Section 7) — validate,
/// resolve IMEI, registered vs unregistered, telemetry vs event, status-change alerting.
/// Broker-agnostic and fully unit-testable.
/// </summary>
public sealed class MessageDispatcher
{
    private readonly MessageParser _parser;
    private readonly IDeviceRegistry _registry;
    private readonly ITelemetrySink _telemetry;
    private readonly IEventSink _events;
    private readonly IDeadLetterSink _deadLetter;
    private readonly IUnregisteredDeviceLog _unregistered;
    private readonly AlertService _alerts;
    private readonly StatusChangeDetector _statusChanges;
    private readonly ITelemetryForwarder _forwarder;
    private readonly ILogger<MessageDispatcher> _logger;

    public MessageDispatcher(
        MessageParser parser,
        IDeviceRegistry registry,
        ITelemetrySink telemetry,
        IEventSink events,
        IDeadLetterSink deadLetter,
        IUnregisteredDeviceLog unregistered,
        AlertService alerts,
        StatusChangeDetector statusChanges,
        ITelemetryForwarder forwarder,
        ILogger<MessageDispatcher> logger)
    {
        _parser = parser;
        _registry = registry;
        _telemetry = telemetry;
        _events = events;
        _deadLetter = deadLetter;
        _unregistered = unregistered;
        _alerts = alerts;
        _statusChanges = statusChanges;
        _forwarder = forwarder;
        _logger = logger;
    }

    public async Task DispatchAsync(InboundMessage message, CancellationToken ct)
    {
        string topic = message.Topic;
        string raw = Encoding.UTF8.GetString(message.Payload.Span);
        var result = _parser.Parse(message.Payload);

        if (!result.IsValid)
        {
            _logger.LogWarning("Rejected message on {Topic}: {Errors}", topic, string.Join("; ", result.Errors));
            await _deadLetter.WriteAsync(topic, raw, result.Errors, ct);
            return;
        }

        string imei = result.DeviceId ?? ImeiFromTopic(topic) ?? "unknown";

        // Spec: IMEI not registered -> no DB insert, temp log only.
        if (!_registry.IsRegistered(imei))
        {
            _logger.LogDebug("Unregistered IMEI {Imei} on {Topic} — writing to temp log only.", imei, topic);
            await _unregistered.WriteAsync(imei, topic, raw, ct);
            return;
        }

        var receivedUtc = message.ReceivedUtc;
        var deviceUtc = result.DeviceUtc ?? receivedUtc; // envelope UTC is authoritative; fall back to arrival
        var device = _registry.Find(imei);

        if (result.MessageType == "event")
        {
            await _events.StoreAsync(
                new DeviceEventRecord(imei, result.ModelType, result.Status, deviceUtc, receivedUtc, raw), ct);
            await _alerts.RaiseAsync(imei, result.Status, "event", ct);
            _statusChanges.HasChanged(imei, result.Status); // keep detector in sync
            return;
        }

        // telemetry
        await _telemetry.StoreAsync(
            new TelemetryRecord(imei, result.ModelType, result.ProjectVersion,
                result.TurbineId ?? device?.TurbineId, result.Status, deviceUtc, receivedUtc, raw), ct);

        // Fan out to the downstream servers (customer cloud + SLDC) at the same time. Each target
        // applies its own rate limit and tag projection; no-op when forwarding is disabled.
        await _forwarder.ForwardAsync(new ForwardMessage(imei, raw), ct);

        // Spec: status change -> insert event record; trigger SMS if enabled.
        if (_statusChanges.HasChanged(imei, result.Status))
        {
            _logger.LogInformation("Status change detected for {Imei} via telemetry -> \"{Status}\".", imei, result.Status);
            await _events.StoreAsync(new DeviceEventRecord(imei, result.ModelType, result.Status, deviceUtc, receivedUtc, raw), ct);
            await _alerts.RaiseAsync(imei, result.Status, "telemetry-status-change", ct);
        }
    }

    /// <summary>Extracts the IMEI from windops/devices/{imei}/telemetry|events.</summary>
    public static string? ImeiFromTopic(string topic)
    {
        var parts = topic.Split('/');
        int idx = Array.IndexOf(parts, "devices");
        return idx >= 0 && idx + 1 < parts.Length ? parts[idx + 1] : null;
    }
}
