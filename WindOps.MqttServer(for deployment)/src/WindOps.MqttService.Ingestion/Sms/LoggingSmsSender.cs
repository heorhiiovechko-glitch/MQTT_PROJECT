using Microsoft.Extensions.Logging;
using WindOps.MqttService.Ingestion.Abstractions;

namespace WindOps.MqttService.Ingestion.Sms;

/// <summary>
/// Placeholder SMS sender that logs instead of sending. The alerting mechanism is fully wired;
/// swapping this for a real gateway client (once the client provides provider/URL/credentials)
/// requires no changes elsewhere.
/// </summary>
public sealed class LoggingSmsSender : ISmsSender
{
    private readonly ILogger<LoggingSmsSender> _logger;
    public LoggingSmsSender(ILogger<LoggingSmsSender> logger) => _logger = logger;

    public Task SendAsync(string phoneNumber, string message, CancellationToken ct)
    {
        _logger.LogInformation("[SMS stub] -> {Phone}: {Message}", phoneNumber, message);
        return Task.CompletedTask;
    }
}
