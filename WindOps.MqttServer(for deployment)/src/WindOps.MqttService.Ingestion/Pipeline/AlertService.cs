using Microsoft.Extensions.Logging;
using WindOps.MqttService.Ingestion.Abstractions;

namespace WindOps.MqttService.Ingestion.Pipeline;

/// <summary>
/// Raises alerts on status change / fault. Looks up the device's alert recipients and
/// dispatches SMS. With an empty registry / no recipients it logs and does nothing else —
/// the mechanism is complete; only the recipient data and gateway remain client-supplied.
/// </summary>
public sealed class AlertService
{
    private readonly IDeviceRegistry _registry;
    private readonly ISmsSender _sms;
    private readonly ILogger<AlertService> _logger;

    public AlertService(IDeviceRegistry registry, ISmsSender sms, ILogger<AlertService> logger)
    {
        _registry = registry;
        _sms = sms;
        _logger = logger;
    }

    public async Task RaiseAsync(string imei, string? status, string source, CancellationToken ct)
    {
        var device = _registry.Find(imei);
        string turbine = device?.TurbineId ?? imei;
        string message = $"WindOps alert: turbine {turbine} status changed to \"{status}\" ({source}).";

        _logger.LogInformation("Alert for {Imei} ({Turbine}): status=\"{Status}\" source={Source}",
            imei, turbine, status, source);

        if (device is null || device.AlertPhones.Count == 0)
        {
            _logger.LogDebug("No alert recipients configured for {Imei}; SMS not sent.", imei);
            return;
        }

        foreach (var phone in device.AlertPhones)
        {
            try
            {
                await _sms.SendAsync(phone, message, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send alert SMS to {Phone} for {Imei}.", phone, imei);
            }
        }
    }
}
