using System.Collections.Concurrent;

namespace WindOps.MqttService.Ingestion.Pipeline;

/// <summary>
/// Tracks the last known status per IMEI and reports transitions. Used to raise events/SMS
/// even from the telemetry stream (a server-side safety net for the device's own /events).
/// </summary>
public sealed class StatusChangeDetector
{
    private readonly ConcurrentDictionary<string, string> _lastStatus = new(StringComparer.Ordinal);

    /// <summary>
    /// Records the latest status for an IMEI and returns true if it changed from the
    /// previously seen value. The first observation for an IMEI is not treated as a change.
    /// </summary>
    public bool HasChanged(string imei, string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return false;

        bool changed = false;
        _lastStatus.AddOrUpdate(imei,
            _ => status,                       // first time seen — no change reported
            (_, previous) =>
            {
                changed = !string.Equals(previous, status, StringComparison.OrdinalIgnoreCase);
                return status;
            });
        return changed;
    }
}
