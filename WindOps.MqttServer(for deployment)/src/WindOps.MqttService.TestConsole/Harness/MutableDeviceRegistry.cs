using System.Collections.Concurrent;
using WindOps.MqttService.Ingestion.Abstractions;

namespace WindOps.MqttService.TestConsole.Harness;

/// <summary>
/// In-memory device registry that the test UI can edit while the service is running (the real
/// service loads its registry once from config/devices.json). Implements the exact same
/// <see cref="IDeviceRegistry"/> contract the dispatcher uses, so the routing behaviour under
/// test is identical to production — only the source of the device list differs.
/// </summary>
public sealed class MutableDeviceRegistry : IDeviceRegistry
{
    private readonly ConcurrentDictionary<string, DeviceInfo> _devices = new(StringComparer.Ordinal);

    public MutableDeviceRegistry(IEnumerable<DeviceInfo> seed)
    {
        foreach (var d in seed)
            if (!string.IsNullOrWhiteSpace(d.Imei))
                _devices[d.Imei] = d;
    }

    public bool IsRegistered(string imei) => _devices.ContainsKey(imei);

    public DeviceInfo? Find(string imei) => _devices.TryGetValue(imei, out var d) ? d : null;

    public int Count => _devices.Count;

    /// <summary>Registers (or replaces) a device at runtime — used by the load tester and the Devices tab.</summary>
    public void AddOrUpdate(DeviceInfo device)
    {
        if (!string.IsNullOrWhiteSpace(device.Imei))
            _devices[device.Imei] = device;
    }
}
