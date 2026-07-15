using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WindOps.MqttService.Ingestion.Abstractions;
using WindOps.MqttService.Ingestion.Configuration;

namespace WindOps.MqttService.Ingestion.Sinks;

/// <summary>
/// Thread-safe append-only JSON Lines writer. One file per day per stream, so the file
/// sinks behave predictably and are easy to inspect during development.
/// </summary>
public sealed class JsonlAppender : IAsyncDisposable
{
    private readonly string _directory;
    private readonly string _prefix;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonlAppender(string directory, string prefix)
    {
        _directory = directory;
        _prefix = prefix;
        Directory.CreateDirectory(_directory);
    }

    public async Task AppendAsync(object record, CancellationToken ct)
    {
        string line = JsonSerializer.Serialize(record) + Environment.NewLine;
        string path = Path.Combine(_directory, $"{_prefix}-{DateTime.UtcNow:yyyyMMdd}.jsonl");

        await _gate.WaitAsync(ct);
        try
        {
            await File.AppendAllTextAsync(path, line, Encoding.UTF8, ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    public ValueTask DisposeAsync()
    {
        _gate.Dispose();
        return ValueTask.CompletedTask;
    }
}

public sealed class FileTelemetrySink : ITelemetrySink
{
    private readonly JsonlAppender _appender;
    public FileTelemetrySink(IOptions<StorageOptions> opts)
        => _appender = new JsonlAppender(Path.Combine(opts.Value.DataDirectory, "telemetry"), "telemetry");

    public Task StoreAsync(TelemetryRecord record, CancellationToken ct) => _appender.AppendAsync(record, ct);
}

public sealed class FileEventSink : IEventSink
{
    private readonly JsonlAppender _appender;
    public FileEventSink(IOptions<StorageOptions> opts)
        => _appender = new JsonlAppender(Path.Combine(opts.Value.DataDirectory, "events"), "events");

    public Task StoreAsync(DeviceEventRecord record, CancellationToken ct) => _appender.AppendAsync(record, ct);
}

public sealed class FileDeadLetterSink : IDeadLetterSink
{
    private readonly JsonlAppender _appender;
    public FileDeadLetterSink(IOptions<StorageOptions> opts)
        => _appender = new JsonlAppender(Path.Combine(opts.Value.DataDirectory, "dead-letter"), "dead-letter");

    public Task WriteAsync(string topic, string rawPayload, IReadOnlyList<string> errors, CancellationToken ct)
        => _appender.AppendAsync(new
        {
            receivedUtc = DateTimeOffset.UtcNow,
            topic,
            errors,
            payload = rawPayload
        }, ct);
}

public sealed class FileUnregisteredDeviceLog : IUnregisteredDeviceLog
{
    private readonly JsonlAppender _appender;
    public FileUnregisteredDeviceLog(IOptions<StorageOptions> opts)
        => _appender = new JsonlAppender(Path.Combine(opts.Value.DataDirectory, "unregistered"), "unregistered");

    public Task WriteAsync(string imei, string topic, string rawPayload, CancellationToken ct)
        => _appender.AppendAsync(new
        {
            receivedUtc = DateTimeOffset.UtcNow,
            imei,
            topic,
            payload = rawPayload
        }, ct);
}
