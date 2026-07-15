using WindOps.MqttService.Domain.Envelopes;
using WindOps.MqttService.Domain.Model;

namespace WindOps.MqttService.Simulator;

/// <summary>
/// Produces spec-valid telemetry and event envelopes for any model type, so the ingestion
/// pipeline can be exercised end-to-end without real turbine hardware.
/// </summary>
public sealed class SampleDataFactory
{
    private readonly Random _rng;

    public SampleDataFactory(int? seed = null) => _rng = seed is { } s ? new Random(s) : new Random();

    public TelemetryEnvelope BuildTelemetry(int modelType, string imei, string turbineId, string status = "Run")
    {
        var def = ModelTypeCatalog.Get(modelType);
        var variant = def.PrimaryVariant;
        var projectVersion = def.ProjectVersions[0];
        var now = DateTime.UtcNow;

        var env = new TelemetryEnvelope
        {
            ModelType = modelType,
            ProjectVersion = projectVersion,
            DeviceId = imei,
            TurbineId = turbineId,
            Timestamp = BuildTimestamp(now),
        };

        foreach (var tag in variant.Tags)
            env.Tags[tag.Name] = SampleValue(tag, imei, turbineId, projectVersion, status, now);

        return env;
    }

    public EventEnvelope BuildEvent(int modelType, string imei, string turbineId, string status)
    {
        var def = ModelTypeCatalog.Get(modelType);
        var projectVersion = def.ProjectVersions[0];
        var now = DateTime.UtcNow;

        var env = new EventEnvelope
        {
            ModelType = modelType,
            ProjectVersion = projectVersion,
            DeviceId = imei,
            TurbineId = turbineId,
            Timestamp = BuildTimestamp(now),
        };

        env.Event["Message_ID"] = "WTWMD";
        env.Event["IMEI"] = imei;
        env.Event["Date_F"] = now.ToString("dd.MM.yyyy");
        env.Event["Time_F"] = now.ToString("HH:mm:ss");
        env.Event["Status"] = status;
        env.Event["Date"] = now.ToString("dd-MMM-yy");
        env.Event["Time"] = now.ToString("HH:mm:ss");
        env.Event["Date_S"] = now.ToString("dd.MM.yyyy");
        env.Event["Time_S"] = now.ToString("HH:mm:ss");
        env.Event["Project_Version"] = projectVersion;
        env.Event["Phone"] = "";
        return env;
    }

    private static DeviceTimestamp BuildTimestamp(DateTime nowUtc) => new()
    {
        Utc = nowUtc.ToString("yyyy-MM-ddTHH:mm:ssZ"),
        DeviceDate = nowUtc.ToString("dd.MM.yyyy"),
        DeviceTime = nowUtc.ToString("HH:mm:ss"),
    };

    private object? SampleValue(TagDefinition tag, string imei, string turbineId, string pv, string status, DateTime now)
    {
        // Fixed header/identity fields
        switch (tag.Name.ToLowerInvariant())
        {
            case "message_id": return "WTWMD";
            case "imei": return imei;
            case "project_version": return pv;
            case "id_number": return turbineId;
            case "status":
            case "status_old":
            case "tag_status": return status;
            case "tag_warning": return "";
            case "tag_yaw_dir": return _rng.Next(2) == 0 ? "CW" : "CCW";
            case "date_f": case "date": case "date_s": case "tag_date": case "gen_init_date":
                return now.ToString("dd.MM.yyyy");
            case "time_f": case "time": case "time_s": case "tag_time": case "gen_init_time":
                return now.ToString("HH:mm:ss");
        }

        return tag.Kind switch
        {
            TagKind.String => "",                                   // Dummy placeholders etc.
            TagKind.Any => 0,                                       // legacy diagnostics default to 0
            _ => Math.Round(_rng.NextDouble() * 1000.0, 2),         // plausible numeric sensor value
        };
    }
}
