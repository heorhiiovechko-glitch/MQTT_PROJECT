using System.Text.Json;
using WindOps.MqttService.Domain.Model;

namespace WindOps.MqttService.Domain.Parsing;

/// <summary>
/// Validates a raw MQTT payload against the envelope + tag rules of the MQTT specs
/// (Embedded v1 Sections 4-7, Type 11 spec Sections 3-5).
/// Purely spec-driven: no broker, DB or client-specific configuration required.
/// </summary>
public sealed class MessageParser
{
    private const int ExpectedSchemaVersion = 1;
    private const int ImeiLength = 15;

    public ParseResult Parse(ReadOnlyMemory<byte> utf8Payload)
    {
        var result = new ParseResult();
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(utf8Payload);
        }
        catch (JsonException ex)
        {
            return result.AddError($"Invalid JSON: {ex.Message}");
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return result.AddError("Payload root must be a JSON object.");

            ValidateEnvelope(root, result);
            if (result.MessageType == "telemetry")
                ValidateTelemetryTags(root, result);
            else if (result.MessageType == "event")
                ValidateEvent(root, result);
        }

        return result;
    }

    public ParseResult Parse(string json) => Parse(System.Text.Encoding.UTF8.GetBytes(json));

    private static void ValidateEnvelope(JsonElement root, ParseResult result)
    {
        // schema_version — always 1 for this spec (Section 4.1)
        if (TryGetInt(root, "schema_version", out var schema))
        {
            if (schema != ExpectedSchemaVersion)
                result.AddError($"schema_version must be {ExpectedSchemaVersion}, got {schema}.");
        }
        else result.AddError("schema_version is missing or not an integer.");

        // message_type
        if (root.TryGetProperty("message_type", out var mt) && mt.ValueKind == JsonValueKind.String)
        {
            result.MessageType = mt.GetString();
            if (result.MessageType is not ("telemetry" or "event"))
                result.AddError($"message_type must be \"telemetry\" or \"event\", got \"{result.MessageType}\".");
        }
        else result.AddError("message_type is missing.");

        // model_type — integer 1-11 (Section 6)
        if (TryGetInt(root, "model_type", out var modelType))
        {
            result.ModelType = modelType;
            if (!ModelTypeCatalog.TryGet(modelType, out _))
                result.AddError($"model_type {modelType} is not in the supported range 1-11.");
        }
        else result.AddError("model_type is missing or not an integer.");

        // project_version — legacy code string, must fit the model_type mapping
        if (root.TryGetProperty("project_version", out var pv) && pv.ValueKind == JsonValueKind.String)
        {
            result.ProjectVersion = pv.GetString();
            if (ModelTypeCatalog.TryGet(result.ModelType, out var def) &&
                !string.IsNullOrEmpty(result.ProjectVersion) &&
                !def.AcceptsProjectVersion(result.ProjectVersion!))
            {
                result.AddWarning(
                    $"project_version \"{result.ProjectVersion}\" is unusual for model_type {result.ModelType} " +
                    $"(expected {string.Join("/", def.ProjectVersions)}).");
            }
        }
        else result.AddError("project_version is missing.");

        // device_id — 15-digit IMEI string
        if (root.TryGetProperty("device_id", out var dev) && dev.ValueKind == JsonValueKind.String)
        {
            result.DeviceId = dev.GetString();
            if (result.DeviceId is null || result.DeviceId.Length != ImeiLength || !result.DeviceId.All(char.IsDigit))
                result.AddWarning($"device_id should be a {ImeiLength}-digit IMEI, got \"{result.DeviceId}\".");
        }
        else result.AddError("device_id is missing.");

        // turbine_id — ID_Number, display label
        if (root.TryGetProperty("turbine_id", out var tid) && tid.ValueKind == JsonValueKind.String)
            result.TurbineId = tid.GetString();
        else
            result.AddWarning("turbine_id is missing.");

        // timestamp.utc — required; device_date / device_time optional
        if (root.TryGetProperty("timestamp", out var ts) && ts.ValueKind == JsonValueKind.Object)
        {
            if (ts.TryGetProperty("utc", out var utc) && utc.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(utc.GetString()))
            {
                if (DateTimeOffset.TryParse(utc.GetString(), System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                        out var parsed))
                    result.DeviceUtc = parsed;
                else
                    result.AddWarning("timestamp.utc is not a valid ISO-8601 timestamp.");
            }
            else result.AddWarning("timestamp.utc is missing or empty.");
        }
        else result.AddWarning("timestamp object is missing.");
    }

    private static void ValidateTelemetryTags(JsonElement root, ParseResult result)
    {
        if (!ModelTypeCatalog.TryGet(result.ModelType, out var def))
            return; // model_type error already recorded

        if (!root.TryGetProperty("tags", out var tags) || tags.ValueKind != JsonValueKind.Object)
        {
            result.AddError("tags object is missing.");
            return;
        }

        var present = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in tags.EnumerateObject())
            present[p.Name] = p.Value;

        var variant = ChooseVariant(def, present);
        result.VariantName = variant.Name;

        // Spec 4.2: include every tag for the model type; null when unavailable — never omit.
        foreach (var tag in variant.RequiredTags)
        {
            if (!present.ContainsKey(tag.Name))
                result.AddError($"Missing required tag \"{tag.Name}\" for model_type {result.ModelType} ({variant.Name}).");
        }

        // Value-kind checks + unexpected tags
        foreach (var (name, value) in present)
        {
            if (variant.TagsByName.TryGetValue(name, out var definition))
                CheckValueKind(definition, value, result);
            else
                result.AddWarning($"Unexpected tag \"{name}\" not defined for model_type {result.ModelType} ({variant.Name}).");
        }

        result.Status = ExtractStatus(present);
    }

    private static void ValidateEvent(JsonElement root, ParseResult result)
    {
        if (!root.TryGetProperty("event", out var evt) || evt.ValueKind != JsonValueKind.Object)
        {
            result.AddError("event object is missing.");
            return;
        }

        // Spec Section 5: event tag names common to all model types.
        foreach (var name in ModelTypeCatalog.EventTags)
        {
            if (!evt.TryGetProperty(name, out _))
                result.AddWarning($"Event field \"{name}\" is missing.");
        }

        if (evt.TryGetProperty("Status", out var st) && st.ValueKind == JsonValueKind.String)
            result.Status = st.GetString();
        else
            result.AddError("event.Status is missing — the alarm cannot be classified.");
    }

    /// <summary>Picks the variant whose required tags are best satisfied by the payload.</summary>
    private static ModelTypeVariant ChooseVariant(ModelTypeDefinition def, IReadOnlyDictionary<string, JsonElement> present)
    {
        if (def.Variants.Count == 1) return def.Variants[0];

        ModelTypeVariant best = def.Variants[0];
        int bestScore = -1;
        foreach (var variant in def.Variants)
        {
            int score = variant.RequiredTags.Count(t => present.ContainsKey(t.Name));
            if (score > bestScore)
            {
                bestScore = score;
                best = variant;
            }
        }
        return best;
    }

    /// <summary>The status tag differs per family: Status (1-10), tag_status (11), Status_Old (6 legacy).</summary>
    private static string? ExtractStatus(IReadOnlyDictionary<string, JsonElement> present)
    {
        foreach (var name in new[] { "Status", "tag_status", "Status_Old" })
        {
            if (present.TryGetValue(name, out var el) && el.ValueKind == JsonValueKind.String)
                return el.GetString();
        }
        return null;
    }

    private static void CheckValueKind(TagDefinition tag, JsonElement value, ParseResult result)
    {
        if (value.ValueKind == JsonValueKind.Null) return; // null allowed for unavailable sensors

        switch (tag.Kind)
        {
            case TagKind.Number when value.ValueKind != JsonValueKind.Number:
                result.AddError($"Tag \"{tag.Name}\" must be a JSON number (or null), got {value.ValueKind}.");
                break;
            case TagKind.String when value.ValueKind != JsonValueKind.String:
                result.AddError($"Tag \"{tag.Name}\" must be a JSON string (or null), got {value.ValueKind}.");
                break;
        }
    }

    private static bool TryGetInt(JsonElement root, string name, out int value)
    {
        value = 0;
        return root.TryGetProperty(name, out var el)
            && el.ValueKind == JsonValueKind.Number
            && el.TryGetInt32(out value);
    }
}
