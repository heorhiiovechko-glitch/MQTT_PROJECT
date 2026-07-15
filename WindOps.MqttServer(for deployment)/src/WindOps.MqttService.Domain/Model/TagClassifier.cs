using System.Text.RegularExpressions;

namespace WindOps.MqttService.Domain.Model;

/// <summary>
/// Classifies a tag name into its expected <see cref="TagKind"/> using the value rules
/// in the MQTT specs. Numeric is the default; text/status/date fields are strings;
/// a handful of legacy diagnostic fields have no fixed type and are treated as <see cref="TagKind.Any"/>.
/// </summary>
public static partial class TagClassifier
{
    // Explicitly textual fields (exact names, case-insensitive).
    private static readonly HashSet<string> StringTags = new(StringComparer.OrdinalIgnoreCase)
    {
        // Header / identity
        "Message_ID", "IMEI", "Project_Version", "ID_Number",
        // Status / warning text
        "Status", "Status_Old", "tag_status", "tag_warning",
        // Direction text
        "tag_yaw_dir",
        // Date / time text (all spelling variants used across the specs)
        "Date_F", "Time_F", "DATE_F", "TIME_F",
        "Date", "Time", "Date_S", "Time_S",
        "tag_date", "tag_time",
        "Gen_Init_Date", "Gen_Init_Time",
    };

    // Legacy diagnostic/placeholder fields whose JSON type the spec does not fix.
    private static readonly HashSet<string> AnyTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "OPC_ID", "Eventlog", "Access_Rights", "Password_Level", "CPCM", "DataScan_Count",
    };

    // Server-side stamps the device may send but the server may overwrite; never required.
    private static readonly HashSet<string> OptionalTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "Date_S", "Time_S",
    };

    [GeneratedRegex(@"^Dummy\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex DummyPattern();

    public static TagKind Classify(string name)
    {
        if (DummyPattern().IsMatch(name)) return TagKind.String; // Dummy1..N are reserved string placeholders
        if (StringTags.Contains(name)) return TagKind.String;
        if (AnyTags.Contains(name)) return TagKind.Any;
        return TagKind.Number;
    }

    public static bool IsOptional(string name) => OptionalTags.Contains(name);

    public static TagDefinition Define(string name)
    {
        name = name.Trim();
        return new TagDefinition(name, Classify(name), IsOptional(name));
    }
}
