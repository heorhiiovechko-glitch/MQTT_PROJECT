namespace WindOps.MqttService.Domain.Model;

/// <summary>
/// The JSON value kind a tag is expected to carry, per the MQTT spec value rules
/// (Section 4.2 of the Embedded spec / 3.2 of the Type 11 spec).
/// </summary>
public enum TagKind
{
    /// <summary>Numeric sensor/counter value. JSON number, or null when unavailable.</summary>
    Number,

    /// <summary>Status/text field. JSON string, or null when unavailable.</summary>
    String,

    /// <summary>
    /// Value whose type is not fixed by the spec (legacy diagnostic/placeholder fields).
    /// Accepts number, string or null.
    /// </summary>
    Any
}
