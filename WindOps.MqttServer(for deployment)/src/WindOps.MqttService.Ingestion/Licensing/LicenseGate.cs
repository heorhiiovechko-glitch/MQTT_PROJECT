using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WindOps.MqttService.Ingestion.Licensing;

/// <summary>
/// Validates the license at startup when enabled. On failure it logs and stops the host, so
/// the service will not process data without a valid license. Disabled by default.
/// </summary>
public sealed class LicenseGate : IHostedService
{
    private readonly LicenseOptions _options;
    private readonly ILicenseValidator _validator;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<LicenseGate> _logger;

    public LicenseGate(
        IOptions<LicenseOptions> options,
        ILicenseValidator validator,
        IHostApplicationLifetime lifetime,
        ILogger<LicenseGate> logger)
    {
        _options = options.Value;
        _validator = validator;
        _lifetime = lifetime;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("License check disabled.");
            return Task.CompletedTask;
        }

        var result = _validator.Validate(_options.Key, DateOnly.FromDateTime(DateTime.UtcNow));
        if (result.IsValid)
        {
            _logger.LogInformation("License valid. {Message}", result.Message);
        }
        else
        {
            _logger.LogCritical("License check failed: {Message} — shutting down.", result.Message);
            _lifetime.StopApplication();
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
