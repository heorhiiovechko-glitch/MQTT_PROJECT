using System.Buffers;
using System.Text;
using System.Text.Json;

namespace WindOps.MqttService.Ingestion.Forwarding;

/// <summary>
/// Produces the exact bytes to forward downstream. With no tag filter the original message is
/// forwarded byte-for-byte (customer cloud gets everything). With a tag filter the envelope is
/// preserved and the <c>tags</c> object is reduced to just the configured tags — this is how the
/// SLDC server receives only the 10 telemetry tags it needs while everything else is dropped.
/// </summary>
public static class TelemetryProjector
{
    public static byte[] Project(string rawJson, IReadOnlyCollection<string>? tagFilter)
    {
        if (tagFilter is null || tagFilter.Count == 0)
            return Encoding.UTF8.GetBytes(rawJson);

        var wanted = new HashSet<string>(tagFilter, StringComparer.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(rawJson);
        var root = doc.RootElement;

        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.NameEquals("tags") && prop.Value.ValueKind == JsonValueKind.Object)
                {
                    writer.WritePropertyName("tags");
                    writer.WriteStartObject();
                    foreach (var tag in prop.Value.EnumerateObject())
                    {
                        if (wanted.Contains(tag.Name))
                            tag.WriteTo(writer);
                    }
                    writer.WriteEndObject();
                }
                else
                {
                    prop.WriteTo(writer);
                }
            }
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }
}
