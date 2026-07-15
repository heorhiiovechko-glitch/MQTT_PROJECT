using System.IO;
using System.Text;
using System.Windows;
using WindOps.MqttService.Ingestion.Abstractions;
using WindOps.MqttService.TestConsole.Harness;

namespace WindOps.MqttService.TestConsole;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Headless smoke test: exercises the embedded broker + real pipeline + publisher +
        // load tester with no UI, writes a report, and exits. Handy for CI / quick verification.
        //   WindOps.TestConsole.exe --selftest [reportPath]
        if (e.Args.Any(a => string.Equals(a, "--selftest", StringComparison.OrdinalIgnoreCase)))
        {
            string? reportPath = e.Args.SkipWhile(a => !a.Equals("--selftest", StringComparison.OrdinalIgnoreCase))
                                       .Skip(1).FirstOrDefault();
            _ = RunSelfTestAsync(reportPath);
            return;
        }

        new MainWindow().Show();
    }

    private async Task RunSelfTestAsync(string? reportPath)
    {
        var report = new StringBuilder();
        var log = new List<string>();
        int exitCode = 0;
        var harness = new TestHarness(line => { lock (log) log.Add(line); });

        try
        {
            string dataDir = Path.Combine(Path.GetTempPath(), "windops-selftest-" + DateTime.Now.ToString("HHmmss"));
            var settings = new HarnessSettings
            {
                UseEmbeddedBroker = true,
                EmbeddedBrokerPort = 1893,
                StorageBackend = "File",
                DataDirectory = dataDir,
                Devices = { new DeviceInfo("865190017532907", "V00001", "SelfTest", Array.Empty<string>()) },
            };

            report.AppendLine("WindOps Test Console - self test");
            report.AppendLine("================================");
            await harness.StartAsync(settings);
            report.AppendLine("[ok] Embedded broker + ingestion pipeline started.");

            // 1. Registered telemetry -> stored
            await using (var pub = await TestPublisher.ConnectAsync(settings, "selftest-pub", CancellationToken.None))
            {
                await pub.PublishAsync(1, "865190017532907", "V00001", false, "Run", CancellationToken.None);
                await pub.PublishAsync(11, "865190017532907", "V00001", true, "Grid Drop", CancellationToken.None);   // event
                await pub.PublishAsync(1, "000000000000000", "UNREG", false, "Run", CancellationToken.None);          // unregistered
                await pub.PublishRawAsync(TestPublisher.Topic("865190017532907", false), "{ broken json ",
                    MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce, CancellationToken.None);                  // dead-letter
            }
            await Task.Delay(800);

            report.AppendLine($"[ok] Feature routing: telemetry={harness.Metrics.Telemetry}, events={harness.Metrics.Events}, " +
                              $"unregistered={harness.Metrics.Unregistered}, dead-letter={harness.Metrics.DeadLetter}");

            bool routingOk = harness.Metrics.Telemetry >= 1 && harness.Metrics.Events >= 1 &&
                             harness.Metrics.Unregistered >= 1 && harness.Metrics.DeadLetter >= 1;
            report.AppendLine(routingOk ? "[PASS] All four routing paths exercised." : "[FAIL] A routing path did not fire.");
            if (!routingOk) exitCode = 1;

            // 2. Small load test
            var tester = new LoadTester(harness);
            var r = await tester.RunAsync(deviceCount: 20, messagesPerDevice: 100, modelType: 1, maxMessagesPerSecond: 0, CancellationToken.None);
            report.AppendLine();
            report.AppendLine($"[load] published {r.Published} in {r.PublishSeconds:F2}s ({r.PublishRate:N0}/s)");
            report.AppendLine($"[load] processed {r.ProcessedTelemetry} end-to-end at {r.ProcessRate:N0} msg/s (settled={r.Settled})");
            report.AppendLine(r.Settled && r.ProcessedTelemetry >= 2000 ? "[PASS] Load processed end-to-end." : "[WARN] Load did not fully settle.");
            if (!r.Settled) exitCode = 1;

            await harness.StopAsync();
            report.AppendLine();
            report.AppendLine("[ok] Service stopped cleanly.");
            report.AppendLine(exitCode == 0 ? "\nRESULT: PASS" : "\nRESULT: FAIL");
        }
        catch (Exception ex)
        {
            report.AppendLine("[EXCEPTION] " + ex);
            report.AppendLine("\nRESULT: FAIL");
            exitCode = 1;
            try { await harness.StopAsync(); } catch { /* ignore */ }
        }

        reportPath ??= Path.Combine(Path.GetTempPath(), "windops-selftest.txt");
        try { await File.WriteAllTextAsync(reportPath, report.ToString()); } catch { /* ignore */ }

        Shutdown(exitCode);
    }
}
