using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using WindOps.MqttService.Ingestion.Configuration;

namespace WindOps.MqttService.Ingestion.Sinks.Postgres;

/// <summary>
/// Periodically deletes telemetry/events older than the configured retention window,
/// keeping the database bounded at the spec's ~300-device, 1 msg/s volume. Disabled when
/// RetentionDays is 0 (keep forever).
/// </summary>
public sealed class PostgresRetentionService : BackgroundService
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly PostgresOptions _options;
    private readonly ILogger<PostgresRetentionService> _logger;

    public PostgresRetentionService(
        NpgsqlDataSource dataSource,
        IOptions<StorageOptions> storage,
        ILogger<PostgresRetentionService> logger)
    {
        _dataSource = dataSource;
        _options = storage.Value.Postgres;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_options.RetentionDays <= 0)
            return;

        var period = TimeSpan.FromHours(Math.Max(1, _options.RetentionSweepHours));
        using var timer = new PeriodicTimer(period);

        do
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Retention sweep failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SweepAsync(CancellationToken ct)
    {
        var cutoff = DateTimeOffset.UtcNow.AddDays(-_options.RetentionDays);
        foreach (var table in new[] { PostgresNaming.Telemetry(_options), PostgresNaming.Events(_options) })
        {
            await using var cmd = _dataSource.CreateCommand($"DELETE FROM {table} WHERE device_utc < @cutoff");
            cmd.Parameters.AddWithValue("cutoff", cutoff);
            int deleted = await cmd.ExecuteNonQueryAsync(ct);
            if (deleted > 0)
                _logger.LogInformation("Retention: removed {Count} row(s) older than {Days} days from {Table}.",
                    deleted, _options.RetentionDays, table);
        }
    }
}
