using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WindOps.MqttService.Ingestion;
using WindOps.MqttService.Ingestion.Abstractions;
using WindOps.MqttService.Ingestion.Mqtt;
using WindOps.MqttService.Ingestion.Pipeline;

namespace WindOps.MqttService.TestConsole.Harness;

/// <summary>
/// Assembles and runs the genuine ingestion pipeline (the same DI wiring the production
/// service uses via <see cref="IngestionServiceCollectionExtensions.AddWindOpsIngestion"/>),
/// optionally behind an in-process broker, and exposes the live registry + metrics to the UI.
/// </summary>
public sealed class TestHarness
{
    private readonly Action<string> _log;
    private IHost? _host;
    private EmbeddedBroker? _broker;

    public TestHarness(Action<string> log) => _log = log;

    public PipelineMetrics Metrics { get; } = new();
    public MutableDeviceRegistry? Registry { get; private set; }
    public HarnessSettings? Current { get; private set; }
    public bool IsRunning => _host is not null;

    public async Task StartAsync(HarnessSettings settings)
    {
        if (_host is not null) return;
        Metrics.Reset();
        Current = settings;

        if (settings.UseEmbeddedBroker)
        {
            _broker = new EmbeddedBroker(settings.EmbeddedBrokerPort);
            await _broker.StartAsync();
            _log($"Embedded broker listening on localhost:{settings.EmbeddedBrokerPort}.");
        }

        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(BuildConfig(settings));

        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(new GuiLoggerProvider(_log));
        builder.Logging.SetMinimumLevel(LogLevel.Information);

        builder.Services.AddWindOpsIngestion(builder.Configuration);
        builder.Services.AddHostedService<IngestionWorker>();
        builder.Services.AddHostedService<MqttIngestionService>();

        // Swap the file registry for the UI-editable one, seeded from the Devices tab.
        Registry = new MutableDeviceRegistry(settings.Devices);
        builder.Services.RemoveAll<IDeviceRegistry>();
        builder.Services.AddSingleton<IDeviceRegistry>(Registry);

        // Wrap sinks + SMS so the UI can count what the pipeline really does.
        Decorate<ITelemetrySink>(builder.Services, inner => new CountingTelemetrySink(inner, Metrics));
        Decorate<IEventSink>(builder.Services, inner => new CountingEventSink(inner, Metrics));
        Decorate<IDeadLetterSink>(builder.Services, inner => new CountingDeadLetterSink(inner, Metrics));
        Decorate<IUnregisteredDeviceLog>(builder.Services, inner => new CountingUnregisteredLog(inner, Metrics));
        Decorate<ISmsSender>(builder.Services, inner => new CountingSmsSender(inner, Metrics));

        _host = builder.Build();
        await _host.StartAsync();

        // Give the managed subscriber a moment to connect + subscribe before we let the UI
        // publish, so the very first messages are not missed by a not-yet-ready subscription.
        await Task.Delay(1200);
    }

    public async Task StopAsync()
    {
        if (_host is not null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(5));
            _host.Dispose();
            _host = null;
        }
        if (_broker is not null)
        {
            await _broker.StopAsync();
            _broker = null;
        }
        Registry = null;
    }

    private static IEnumerable<KeyValuePair<string, string?>> BuildConfig(HarnessSettings s)
    {
        var d = new Dictionary<string, string?>
        {
            ["Mqtt:Host"] = s.EffectiveHost,
            ["Mqtt:Port"] = s.EffectivePort.ToString(),
            ["Mqtt:UseTls"] = s.EffectiveTls.ToString(),
            ["Mqtt:AllowUntrustedCertificates"] = s.AllowUntrustedCertificates.ToString(),
            ["Mqtt:Username"] = string.IsNullOrWhiteSpace(s.Username) ? null : s.Username,
            ["Mqtt:Password"] = string.IsNullOrWhiteSpace(s.Password) ? null : s.Password,
            ["Mqtt:ClientId"] = s.ClientId,

            ["Pipeline:Shards"] = s.Shards.ToString(),
            ["Pipeline:QueueCapacityPerShard"] = s.QueueCapacityPerShard.ToString(),

            ["Storage:Backend"] = s.StorageBackend,
            ["Storage:DataDirectory"] = s.DataDirectory,
            ["Storage:Postgres:ConnectionString"] = s.PostgresConnectionString,
            ["Storage:Postgres:AutoCreateSchema"] = s.PostgresAutoCreateSchema.ToString(),
            ["Storage:Postgres:RetentionDays"] = s.PostgresRetentionDays.ToString(),

            ["Sms:Provider"] = s.SmsProvider,
            ["Sms:Http:UrlTemplate"] = s.SmsUrlTemplate,
            ["Sms:Http:Method"] = s.SmsMethod,
            ["Sms:Http:AuthorizationHeader"] = string.IsNullOrWhiteSpace(s.SmsAuthorizationHeader) ? null : s.SmsAuthorizationHeader,

            ["License:Enabled"] = s.LicenseEnabled.ToString(),
            ["License:Key"] = s.LicenseKey,
            ["License:Secret"] = s.LicenseSecret,
        };
        return d;
    }

    /// <summary>
    /// Replaces a singleton service registration with a wrapper around the original instance,
    /// so we can observe (count) it without touching the production wiring.
    /// </summary>
    private static void Decorate<TInterface>(IServiceCollection services, Func<TInterface, TInterface> wrap)
        where TInterface : class
    {
        var descriptor = services.LastOrDefault(x => x.ServiceType == typeof(TInterface));
        if (descriptor is null) return;
        services.Remove(descriptor);

        services.AddSingleton(typeof(TInterface), sp =>
        {
            TInterface inner =
                (TInterface?)descriptor.ImplementationInstance
                ?? (TInterface?)descriptor.ImplementationFactory?.Invoke(sp)
                ?? (TInterface)ActivatorUtilities.CreateInstance(sp, descriptor.ImplementationType!);
            return wrap(inner);
        });
    }
}
