using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using MQTTnet.Protocol;
using WindOps.MqttService.Ingestion.Abstractions;
using WindOps.MqttService.Ingestion.Licensing;
using WindOps.MqttService.TestConsole.Harness;

namespace WindOps.MqttService.TestConsole;

public partial class MainWindow : Window
{
    private readonly TestHarness _harness;
    private readonly ObservableCollection<DeviceRow> _devices = new();
    private readonly DispatcherTimer _timer;
    private readonly object _logGate = new();
    private readonly List<string> _logBuffer = new();
    private bool _logDirty;

    public MainWindow()
    {
        InitializeComponent();

        _harness = new TestHarness(AppendLog);

        DevicesGrid.ItemsSource = _devices;
        _devices.Add(new DeviceRow { Imei = "865190017532907", TurbineId = "V00001", CustomerName = "Customer A", Phones = "+911234567890" });

        for (int t = 1; t <= 11; t++)
        {
            PubTypeCombo.Items.Add(t);
            LoadTypeCombo.Items.Add(t);
        }
        PubTypeCombo.SelectedIndex = 0;
        LoadTypeCombo.SelectedIndex = 0;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();

        Closing += OnClosing;
        SetRunningState(false);
    }

    // ---------- Start / Stop ----------

    private async void StartButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StartButton.IsEnabled = false;
            var settings = ReadSettings();
            AppendLog($"Starting service — broker {settings.EffectiveHost}:{settings.EffectivePort}, storage {settings.StorageBackend}, {settings.Devices.Count} registered device(s).");
            await _harness.StartAsync(settings);
            SetRunningState(true);
            AppendLog("Service started. Subscribed and ready.");
        }
        catch (Exception ex)
        {
            AppendLog("ERROR starting service: " + ex.Message);
            MessageBox.Show(ex.Message, "Could not start", MessageBoxButton.OK, MessageBoxImage.Error);
            try { await _harness.StopAsync(); } catch { /* ignore */ }
            SetRunningState(false);
        }
    }

    private async void StopButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StopButton.IsEnabled = false;
            await _harness.StopAsync();
            AppendLog("Service stopped.");
        }
        catch (Exception ex)
        {
            AppendLog("ERROR stopping service: " + ex.Message);
        }
        finally
        {
            SetRunningState(false);
        }
    }

    private void SetRunningState(bool running)
    {
        StartButton.IsEnabled = !running;
        StopButton.IsEnabled = running;
        StartMenuItem.IsEnabled = !running;
        StopMenuItem.IsEnabled = running;
        StatusDot.Fill = (Brush)FindResource(running ? "Accent" : "Danger");
        StatusText.Text = running ? "Running" : "Stopped";
    }

    // ---------- Menu ----------

    private void ExitMenu_Click(object sender, RoutedEventArgs e) => Close();

    private void ShowGuide_Click(object sender, RoutedEventArgs e) => ConfigTabs.SelectedItem = GuideTab;

    // ---------- Publish ----------

    private async void Publish_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureRunning()) return;
        int type = (int)(PubTypeCombo.SelectedItem ?? 1);
        bool asEvent = PubKindCombo.SelectedIndex == 1;
        string imei = PubImeiBox.Text.Trim();
        string turbine = PubTurbineBox.Text.Trim();
        string status = string.IsNullOrWhiteSpace(PubStatusBox.Text) ? "Run" : PubStatusBox.Text.Trim();

        await SafePublish(async pub =>
        {
            await pub.PublishAsync(type, imei, turbine, asEvent, status, CancellationToken.None);
            AppendLog($"Published type {type} {(asEvent ? "event" : "telemetry")} for {imei} (status \"{status}\").");
        });
    }

    private async void PublishUnregistered_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureRunning()) return;
        int type = (int)(PubTypeCombo.SelectedItem ?? 1);
        const string imei = "000000000000000";
        await SafePublish(async pub =>
        {
            await pub.PublishAsync(type, imei, "UNREG", false, "Run", CancellationToken.None);
            AppendLog($"Published type {type} telemetry from UNREGISTERED IMEI {imei} — expect it in the unregistered log.");
        });
    }

    private async void PublishBroken_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureRunning()) return;
        string imei = PubImeiBox.Text.Trim();
        bool asEvent = PubKindCombo.SelectedIndex == 1;
        await SafePublish(async pub =>
        {
            await pub.PublishRawAsync(TestPublisher.Topic(imei, asEvent), "{ this is not valid json ", MqttQualityOfServiceLevel.AtLeastOnce, CancellationToken.None);
            AppendLog("Published broken JSON — expect it in the dead-letter log with the rejection reason.");
        });
    }

    private void FillSample_Click(object sender, RoutedEventArgs e)
    {
        int type = (int)(PubTypeCombo.SelectedItem ?? 1);
        bool asEvent = PubKindCombo.SelectedIndex == 1;
        string imei = PubImeiBox.Text.Trim();
        string turbine = PubTurbineBox.Text.Trim();
        string status = string.IsNullOrWhiteSpace(PubStatusBox.Text) ? "Run" : PubStatusBox.Text.Trim();
        try
        {
            string json = TestPublisher.BuildPayload(type, imei, turbine, asEvent, status);
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            CustomPayloadBox.Text = System.Text.Json.JsonSerializer.Serialize(
                doc.RootElement, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            AppendLog($"Filled the editor with a sample type {type} {(asEvent ? "event" : "telemetry")} payload — edit it, then click \"Publish this JSON\".");
        }
        catch (Exception ex)
        {
            AppendLog("ERROR building sample: " + ex.Message);
        }
    }

    private async void PublishCustom_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureRunning()) return;
        string payload = CustomPayloadBox.Text;
        if (string.IsNullOrWhiteSpace(payload))
        {
            AppendLog("Custom payload is empty. Click \"Fill with sample\" or paste your own JSON first.");
            return;
        }
        bool asEvent = PubKindCombo.SelectedIndex == 1;
        string imei = PubImeiBox.Text.Trim();
        await SafePublish(async pub =>
        {
            await pub.PublishRawAsync(TestPublisher.Topic(imei, asEvent), payload,
                MqttQualityOfServiceLevel.AtLeastOnce, CancellationToken.None);
            AppendLog($"Published custom {(asEvent ? "event" : "telemetry")} payload ({payload.Length} chars) for {imei}. Watch the metrics/log for how the service handled it.");
        });
    }

    private async Task SafePublish(Func<TestPublisher, Task> action)
    {
        try
        {
            await using var pub = await TestPublisher.ConnectAsync(_harness.Current!, "windops-ui-publisher", CancellationToken.None);
            await action(pub);
        }
        catch (Exception ex)
        {
            AppendLog("ERROR publishing: " + ex.Message);
        }
    }

    // ---------- Load test ----------

    private async void RunLoad_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureRunning()) return;

        int devices = ParseInt(LoadDevicesBox.Text, 300);
        int perDevice = ParseInt(LoadPerDeviceBox.Text, 20);
        int type = (int)(LoadTypeCombo.SelectedItem ?? 1);
        int rate = ParseInt(LoadRateBox.Text, 0);
        int total = Math.Max(1, devices) * Math.Max(1, perDevice);

        RunLoadButton.IsEnabled = false;
        LoadResultText.Text = $"Running… publishing {total:N0} messages across {devices:N0} device(s).";
        try
        {
            var tester = new LoadTester(_harness);
            var r = await tester.RunAsync(devices, perDevice, type, rate, CancellationToken.None);
            LoadResultText.Text =
                $"Published : {r.Published:N0} msgs in {r.PublishSeconds:F2}s  ({r.PublishRate:N0}/s)\n" +
                $"Processed : {r.ProcessedTelemetry:N0} msgs end-to-end\n" +
                $"Throughput: {r.ProcessRate:N0} msgs/s  (receive→validate→route→store)\n" +
                (r.Settled ? "Status    : all messages processed ✔" : "Status    : timed out before all were processed");
            AppendLog($"Load test done: {r.Published:N0} published, {r.ProcessedTelemetry:N0} processed, {r.ProcessRate:N0} msg/s.");
        }
        catch (Exception ex)
        {
            LoadResultText.Text = "Load test failed: " + ex.Message;
            AppendLog("ERROR in load test: " + ex.Message);
        }
        finally
        {
            RunLoadButton.IsEnabled = true;
        }
    }

    // ---------- Config helpers ----------

    private HarnessSettings ReadSettings()
    {
        DevicesGrid.CommitEdit(DataGridEditingUnit.Row, true);

        var settings = new HarnessSettings
        {
            UseEmbeddedBroker = EmbeddedBrokerCheck.IsChecked == true,
            EmbeddedBrokerPort = ParseInt(BrokerPortBox.Text, 1883),
            Host = HostBox.Text.Trim(),
            Port = ParseInt(PortBox.Text, 8883),
            UseTls = TlsCheck.IsChecked == true,
            AllowUntrustedCertificates = AllowUntrustedCheck.IsChecked == true,
            Username = UsernameBox.Text,
            Password = PasswordBox.Password,
            ClientId = string.IsNullOrWhiteSpace(ClientIdBox.Text) ? "windops-ingestion" : ClientIdBox.Text.Trim(),

            Shards = ParseInt(ShardsBox.Text, 4),
            QueueCapacityPerShard = ParseInt(QueueCapacityBox.Text, 5000),

            StorageBackend = ComboText(StorageBackendCombo, "File"),
            DataDirectory = string.IsNullOrWhiteSpace(DataDirBox.Text) ? "data" : DataDirBox.Text.Trim(),
            PostgresConnectionString = PgConnBox.Text.Trim(),
            PostgresAutoCreateSchema = PgAutoSchemaCheck.IsChecked == true,
            PostgresRetentionDays = ParseInt(PgRetentionBox.Text, 40),

            SmsProvider = ComboText(SmsProviderCombo, "Logging"),
            SmsUrlTemplate = SmsUrlBox.Text.Trim(),
            SmsMethod = string.IsNullOrWhiteSpace(SmsMethodBox.Text) ? "GET" : SmsMethodBox.Text.Trim(),
            SmsAuthorizationHeader = SmsAuthBox.Text,

            LicenseEnabled = LicenseEnabledCheck.IsChecked == true,
            LicenseKey = LicenseKeyBox.Text.Trim(),
            LicenseSecret = string.IsNullOrWhiteSpace(LicenseSecretBox.Text) ? "WINDOPS" : LicenseSecretBox.Text.Trim(),
        };

        foreach (var row in _devices)
        {
            if (string.IsNullOrWhiteSpace(row.Imei)) continue;
            var phones = (row.Phones ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            settings.Devices.Add(new DeviceInfo(row.Imei.Trim(), row.TurbineId, row.CustomerName, phones));
        }
        return settings;
    }

    private void EmbeddedBroker_Toggled(object sender, RoutedEventArgs e) { /* fields stay editable; effective values chosen at start */ }

    private void StorageBackend_Changed(object sender, SelectionChangedEventArgs e) { /* no-op: read at start */ }

    private void GenerateKey_Click(object sender, RoutedEventArgs e)
    {
        string secret = string.IsNullOrWhiteSpace(LicenseSecretBox.Text) ? "WINDOPS" : LicenseSecretBox.Text.Trim();
        var expiry = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1));
        LicenseKeyBox.Text = KeyLicenseValidator.GenerateKey(expiry, secret);
        AppendLog($"Generated license key valid until {expiry:yyyy-MM-dd}.");
    }

    private void AddSampleDevice_Click(object sender, RoutedEventArgs e)
    {
        int n = _devices.Count + 1;
        _devices.Add(new DeviceRow { Imei = $"86519001753{n:0000}", TurbineId = $"V{n:00000}", CustomerName = "Customer", Phones = "" });
    }

    private void ClearDevices_Click(object sender, RoutedEventArgs e) => _devices.Clear();

    // ---------- Log + metrics ----------

    private void Tick()
    {
        TelemetryValue.Text = _harness.Metrics.Telemetry.ToString("N0", CultureInfo.InvariantCulture);
        EventsValue.Text = _harness.Metrics.Events.ToString("N0", CultureInfo.InvariantCulture);
        UnregValue.Text = _harness.Metrics.Unregistered.ToString("N0", CultureInfo.InvariantCulture);
        DeadValue.Text = _harness.Metrics.DeadLetter.ToString("N0", CultureInfo.InvariantCulture);
        SmsValue.Text = _harness.Metrics.Sms.ToString("N0", CultureInfo.InvariantCulture);

        bool flush;
        lock (_logGate) flush = _logDirty;
        if (flush) FlushLog();
    }

    private void AppendLog(string line)
    {
        lock (_logGate)
        {
            _logBuffer.Add(line);
            if (_logBuffer.Count > 1000) _logBuffer.RemoveRange(0, _logBuffer.Count - 1000);
            _logDirty = true;
        }
    }

    private void FlushLog()
    {
        string text;
        lock (_logGate)
        {
            text = string.Join(Environment.NewLine, _logBuffer);
            _logDirty = false;
        }
        LogBox.Text = text;
        LogBox.ScrollToEnd();
    }

    private void ClearLog_Click(object sender, RoutedEventArgs e)
    {
        lock (_logGate) { _logBuffer.Clear(); _logDirty = false; }
        LogBox.Clear();
    }

    // ---------- misc ----------

    private bool EnsureRunning()
    {
        if (_harness.IsRunning) return true;
        AppendLog("Start the service first.");
        return false;
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        _timer.Stop();
        try { await _harness.StopAsync(); } catch { /* ignore on shutdown */ }
    }

    private static string ComboText(ComboBox combo, string fallback) =>
        (combo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? fallback;

    private static int ParseInt(string? text, int fallback) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : fallback;
}

/// <summary>Editable row backing the Devices grid.</summary>
public sealed class DeviceRow
{
    public string? Imei { get; set; }
    public string? TurbineId { get; set; }
    public string? CustomerName { get; set; }
    public string? Phones { get; set; }
}
