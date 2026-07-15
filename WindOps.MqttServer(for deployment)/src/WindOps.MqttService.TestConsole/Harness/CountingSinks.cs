using WindOps.MqttService.Ingestion.Abstractions;

namespace WindOps.MqttService.TestConsole.Harness;

// Thin decorators that wrap the real sinks so the UI can count what the pipeline actually
// stored, without changing any production code. Each one increments a live counter and then
// delegates to the genuine File/Postgres sink underneath.

public sealed class CountingTelemetrySink : ITelemetrySink
{
    private readonly ITelemetrySink _inner;
    private readonly PipelineMetrics _metrics;
    public CountingTelemetrySink(ITelemetrySink inner, PipelineMetrics metrics) => (_inner, _metrics) = (inner, metrics);

    public Task StoreAsync(TelemetryRecord record, CancellationToken ct)
    {
        _metrics.IncTelemetry();
        return _inner.StoreAsync(record, ct);
    }
}

public sealed class CountingEventSink : IEventSink
{
    private readonly IEventSink _inner;
    private readonly PipelineMetrics _metrics;
    public CountingEventSink(IEventSink inner, PipelineMetrics metrics) => (_inner, _metrics) = (inner, metrics);

    public Task StoreAsync(DeviceEventRecord record, CancellationToken ct)
    {
        _metrics.IncEvents();
        return _inner.StoreAsync(record, ct);
    }
}

public sealed class CountingDeadLetterSink : IDeadLetterSink
{
    private readonly IDeadLetterSink _inner;
    private readonly PipelineMetrics _metrics;
    public CountingDeadLetterSink(IDeadLetterSink inner, PipelineMetrics metrics) => (_inner, _metrics) = (inner, metrics);

    public Task WriteAsync(string topic, string rawPayload, IReadOnlyList<string> errors, CancellationToken ct)
    {
        _metrics.IncDeadLetter();
        return _inner.WriteAsync(topic, rawPayload, errors, ct);
    }
}

public sealed class CountingUnregisteredLog : IUnregisteredDeviceLog
{
    private readonly IUnregisteredDeviceLog _inner;
    private readonly PipelineMetrics _metrics;
    public CountingUnregisteredLog(IUnregisteredDeviceLog inner, PipelineMetrics metrics) => (_inner, _metrics) = (inner, metrics);

    public Task WriteAsync(string imei, string topic, string rawPayload, CancellationToken ct)
    {
        _metrics.IncUnregistered();
        return _inner.WriteAsync(imei, topic, rawPayload, ct);
    }
}

/// <summary>Counts SMS alerts, then delegates to the real sender (logging or HTTP gateway).</summary>
public sealed class CountingSmsSender : ISmsSender
{
    private readonly ISmsSender _inner;
    private readonly PipelineMetrics _metrics;
    public CountingSmsSender(ISmsSender inner, PipelineMetrics metrics) => (_inner, _metrics) = (inner, metrics);

    public Task SendAsync(string phoneNumber, string message, CancellationToken ct)
    {
        _metrics.IncSms();
        return _inner.SendAsync(phoneNumber, message, ct);
    }
}
