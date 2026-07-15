using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using WindOps.MqttService.Ingestion.Configuration;

namespace WindOps.MqttService.Ingestion.Sinks.Postgres;

/// <summary>
/// Creates the telemetry/event tables and indexes on startup (idempotent) so the client only
/// has to point the service at an empty PostgreSQL database. Runs before the workers start.
/// Schema is JSONB-based: key columns for querying plus the full payload as JSONB.
/// </summary>
public sealed class PostgresSchemaInitializer : IHostedService
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly PostgresOptions _options;
    private readonly ILogger<PostgresSchemaInitializer> _logger;

    public PostgresSchemaInitializer(
        NpgsqlDataSource dataSource,
        IOptions<StorageOptions> storage,
        ILogger<PostgresSchemaInitializer> logger)
    {
        _dataSource = dataSource;
        _options = storage.Value.Postgres;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.AutoCreateSchema)
            return;

        string telemetry = PostgresNaming.Telemetry(_options);
        string events = PostgresNaming.Events(_options);

        const string idColumn = "id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY";
        string schema = _options.Schema.Replace("\"", "\"\"");

        string sql = $"""
            CREATE SCHEMA IF NOT EXISTS "{schema}";

            CREATE TABLE IF NOT EXISTS {telemetry} (
                {idColumn},
                imei            TEXT        NOT NULL,
                model_type      INT         NOT NULL,
                project_version TEXT,
                turbine_id      TEXT,
                status          TEXT,
                device_utc      TIMESTAMPTZ NOT NULL,
                received_utc    TIMESTAMPTZ NOT NULL,
                payload         JSONB       NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_telemetry_imei_time ON {telemetry} (imei, device_utc DESC);
            CREATE INDEX IF NOT EXISTS ix_telemetry_time      ON {telemetry} (device_utc);

            CREATE TABLE IF NOT EXISTS {events} (
                {idColumn},
                imei            TEXT        NOT NULL,
                model_type      INT         NOT NULL,
                status          TEXT,
                device_utc      TIMESTAMPTZ NOT NULL,
                received_utc    TIMESTAMPTZ NOT NULL,
                payload         JSONB       NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_events_imei_time ON {events} (imei, device_utc DESC);
            CREATE INDEX IF NOT EXISTS ix_events_time      ON {events} (device_utc);
            """;

        try
        {
            await using var cmd = _dataSource.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync(cancellationToken);
            _logger.LogInformation("PostgreSQL schema ready ({Telemetry}, {Events}).", telemetry, events);
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Failed to initialise PostgreSQL schema. Check Storage:Postgres:ConnectionString.");
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
