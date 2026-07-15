namespace WindOps.MqttService.TestConsole.Harness;

/// <summary>
/// Thread-safe live counters shared between the running pipeline (via the counting sink
/// decorators) and the UI polling timer. Everything is a plain interlocked long so reads and
/// writes are lock-free.
/// </summary>
public sealed class PipelineMetrics
{
    private long _telemetry;
    private long _events;
    private long _unregistered;
    private long _deadLetter;
    private long _sms;

    public long Telemetry => Interlocked.Read(ref _telemetry);
    public long Events => Interlocked.Read(ref _events);
    public long Unregistered => Interlocked.Read(ref _unregistered);
    public long DeadLetter => Interlocked.Read(ref _deadLetter);
    public long Sms => Interlocked.Read(ref _sms);

    public long Total => Telemetry + Events + Unregistered + DeadLetter;

    public void IncTelemetry() => Interlocked.Increment(ref _telemetry);
    public void IncEvents() => Interlocked.Increment(ref _events);
    public void IncUnregistered() => Interlocked.Increment(ref _unregistered);
    public void IncDeadLetter() => Interlocked.Increment(ref _deadLetter);
    public void IncSms() => Interlocked.Increment(ref _sms);

    public void Reset()
    {
        Interlocked.Exchange(ref _telemetry, 0);
        Interlocked.Exchange(ref _events, 0);
        Interlocked.Exchange(ref _unregistered, 0);
        Interlocked.Exchange(ref _deadLetter, 0);
        Interlocked.Exchange(ref _sms, 0);
    }
}
