using WindOps.MqttService.Ingestion.Configuration;

namespace WindOps.MqttService.Ingestion.Sinks.Postgres;

/// <summary>Builds safely-quoted, schema-qualified table names from configuration.</summary>
internal static class PostgresNaming
{
    public static string Telemetry(PostgresOptions o) => Qualify(o.Schema, o.TelemetryTable);
    public static string Events(PostgresOptions o) => Qualify(o.Schema, o.EventTable);

    public static string Qualify(string schema, string table) => $"{Quote(schema)}.{Quote(table)}";

    private static string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"") + "\"";
}
