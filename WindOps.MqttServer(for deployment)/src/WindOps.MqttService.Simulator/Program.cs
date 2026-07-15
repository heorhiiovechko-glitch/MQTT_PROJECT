using System.Text.Json;
using WindOps.MqttService.Domain.Model;
using WindOps.MqttService.Domain.Parsing;
using WindOps.MqttService.Simulator;

// Simple device simulator / self-check harness.
//
//   dotnet run --project src/WindOps.MqttService.Simulator -- --type 1
//   dotnet run --project src/WindOps.MqttService.Simulator -- --type 11 --event
//   dotnet run --project src/WindOps.MqttService.Simulator -- --all        (validate every type)

var options = new JsonSerializerOptions { WriteIndented = true };
var factory = new SampleDataFactory(seed: 42);
var parser = new MessageParser();

string imei = GetArg(args, "--imei") ?? "865190017532907";
bool emitEvent = args.Contains("--event");

if (args.Contains("--all"))
{
    RunAll();
    return;
}

int type = int.TryParse(GetArg(args, "--type"), out var t) ? t : 1;
if (!ModelTypeCatalog.TryGet(type, out var def))
{
    Console.Error.WriteLine($"Unknown model_type {type} (expected 1-11).");
    Environment.Exit(2);
    return;
}

string turbineId = GetArg(args, "--turbine") ?? DefaultTurbineId(def);

string json = emitEvent
    ? JsonSerializer.Serialize(factory.BuildEvent(type, imei, turbineId, "Grid Drop"), options)
    : JsonSerializer.Serialize(factory.BuildTelemetry(type, imei, turbineId), options);

Console.WriteLine(json);

// Self-check: the payload we just produced must pass our own validator.
var check = parser.Parse(json);
Console.Error.WriteLine($"[self-check] {check}");
foreach (var w in check.Warnings) Console.Error.WriteLine($"  warn: {w}");
foreach (var e in check.Errors) Console.Error.WriteLine($"  ERROR: {e}");
Environment.Exit(check.IsValid ? 0 : 1);

void RunAll()
{
    int failures = 0;
    foreach (var d in ModelTypeCatalog.All.OrderBy(x => x.ModelType))
    {
        string tid = DefaultTurbineId(d);
        foreach (var (label, payload) in new[]
        {
            ("telemetry", JsonSerializer.Serialize(factory.BuildTelemetry(d.ModelType, imei, tid))),
            ("event", JsonSerializer.Serialize(factory.BuildEvent(d.ModelType, imei, tid, "Fault"))),
        })
        {
            var r = parser.Parse(payload);
            int tagCount = d.PrimaryVariant.Tags.Count;
            Console.WriteLine($"Type {d.ModelType,2} {label,-9} -> {(r.IsValid ? "PASS" : "FAIL")} " +
                              $"(variant={r.VariantName ?? "-"}, tags={tagCount}, warnings={r.Warnings.Count})");
            if (!r.IsValid)
            {
                failures++;
                foreach (var e in r.Errors) Console.WriteLine($"        ERROR: {e}");
            }
        }
    }
    Console.WriteLine(failures == 0 ? "\nAll model types validated OK." : $"\n{failures} check(s) FAILED.");
    Environment.Exit(failures == 0 ? 0 : 1);
}

static string DefaultTurbineId(ModelTypeDefinition def)
{
    char prefix = def.ProjectVersions[0] switch
    {
        "WTV" => 'V',
        "WTN" or "WTP" or "WTC" => 'N',
        "WTM" => 'M',
        "WTE" => 'E',
        "WTD" => 'D',
        "WTS" => 'S',
        _ => 'X',
    };
    return $"{prefix}{def.ModelType:00000}";
}

static string? GetArg(string[] args, string name)
{
    int i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}
