using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;
using WindOps.MqttService.Ingestion.Abstractions;
using WindOps.MqttService.Ingestion.Configuration;

namespace WindOps.MqttService.Ingestion.Sinks.Postgres;

/// <summary>Inserts validated telemetry into PostgreSQL (JSONB payload + queryable key columns).</summary>
public sealed class PostgresTelemetrySink : ITelemetrySink
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly string _insertSql;

    public PostgresTelemetrySink(NpgsqlDataSource dataSource, IOptions<StorageOptions> storage)
    {
        _dataSource = dataSource;
        string table = PostgresNaming.Telemetry(storage.Value.Postgres);
        _insertSql =
            $"INSERT INTO {table} (imei, model_type, project_version, turbine_id, status, device_utc, received_utc, payload) " +
            "VALUES (@imei, @model_type, @project_version, @turbine_id, @status, @device_utc, @received_utc, @payload)";
    }

    public async Task StoreAsync(TelemetryRecord record, CancellationToken ct)
    {
        await using var cmd = _dataSource.CreateCommand(_insertSql);
        cmd.Parameters.AddWithValue("imei", record.Imei);
        cmd.Parameters.AddWithValue("model_type", record.ModelType);
        cmd.Parameters.AddWithValue("project_version", (object?)record.ProjectVersion ?? DBNull.Value);
        cmd.Parameters.AddWithValue("turbine_id", (object?)record.TurbineId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("status", (object?)record.Status ?? DBNull.Value);
        cmd.Parameters.AddWithValue("device_utc", record.DeviceUtc);
        cmd.Parameters.AddWithValue("received_utc", record.ReceivedUtc);
        cmd.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = record.RawJson });
        await cmd.ExecuteNonQueryAsync(ct);
    }
}

/// <summary>Inserts validated events/alarms into PostgreSQL.</summary>
public sealed class PostgresEventSink : IEventSink
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly string _insertSql;

    public PostgresEventSink(NpgsqlDataSource dataSource, IOptions<StorageOptions> storage)
    {
        _dataSource = dataSource;
        string table = PostgresNaming.Events(storage.Value.Postgres);
        _insertSql =
            $"INSERT INTO {table} (imei, model_type, status, device_utc, received_utc, payload) " +
            "VALUES (@imei, @model_type, @status, @device_utc, @received_utc, @payload)";
    }

    public async Task StoreAsync(DeviceEventRecord record, CancellationToken ct)
    {
        await using var cmd = _dataSource.CreateCommand(_insertSql);
        cmd.Parameters.AddWithValue("imei", record.Imei);
        cmd.Parameters.AddWithValue("model_type", record.ModelType);
        cmd.Parameters.AddWithValue("status", (object?)record.Status ?? DBNull.Value);
        cmd.Parameters.AddWithValue("device_utc", record.DeviceUtc);
        cmd.Parameters.AddWithValue("received_utc", record.ReceivedUtc);
        cmd.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = record.RawJson });
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
