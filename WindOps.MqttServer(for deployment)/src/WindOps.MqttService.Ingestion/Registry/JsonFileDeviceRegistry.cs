using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WindOps.MqttService.Ingestion.Abstractions;
using WindOps.MqttService.Ingestion.Configuration;

namespace WindOps.MqttService.Ingestion.Registry;

/// <summary>
/// Device registry backed by a JSON file (config/devices.json). This is a stand-in for the
/// real admin-panel registry: same interface, swappable for a database-backed implementation
/// once the client provides the production registry. An absent file means "no devices
/// registered" — every IMEI then routes to the unregistered temp log, per spec.
/// </summary>
public sealed class JsonFileDeviceRegistry : IDeviceRegistry
{
    private readonly Dictionary<string, DeviceInfo> _devices;

    public JsonFileDeviceRegistry(IOptions<StorageOptions> opts, ILogger<JsonFileDeviceRegistry> logger)
    {
        _devices = new Dictionary<string, DeviceInfo>(StringComparer.Ordinal);
        string path = opts.Value.RegistryFile;

        if (!File.Exists(path))
        {
            logger.LogWarning("Device registry file '{Path}' not found — all IMEIs will be treated as unregistered.", path);
            return;
        }

        try
        {
            var entries = JsonSerializer.Deserialize<List<DeviceEntry>>(File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

            foreach (var e in entries.Where(e => !string.IsNullOrWhiteSpace(e.Imei)))
                _devices[e.Imei!] = new DeviceInfo(e.Imei!, e.TurbineId, e.CustomerName, e.AlertPhones ?? new List<string>());

            logger.LogInformation("Loaded {Count} registered device(s) from '{Path}'.", _devices.Count, path);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to read device registry '{Path}'.", path);
        }
    }

    public bool IsRegistered(string imei) => _devices.ContainsKey(imei);

    public DeviceInfo? Find(string imei) => _devices.TryGetValue(imei, out var d) ? d : null;

    private sealed class DeviceEntry
    {
        public string? Imei { get; set; }
        public string? TurbineId { get; set; }
        public string? CustomerName { get; set; }
        public List<string>? AlertPhones { get; set; }
    }
}
