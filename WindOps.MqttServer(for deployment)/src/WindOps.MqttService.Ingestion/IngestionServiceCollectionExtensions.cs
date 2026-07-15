using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using WindOps.MqttService.Domain.Parsing;
using WindOps.MqttService.Ingestion.Abstractions;
using WindOps.MqttService.Ingestion.Configuration;
using WindOps.MqttService.Ingestion.Forwarding;
using WindOps.MqttService.Ingestion.Licensing;
using WindOps.MqttService.Ingestion.Pipeline;
using WindOps.MqttService.Ingestion.Registry;
using WindOps.MqttService.Ingestion.Sinks;
using WindOps.MqttService.Ingestion.Sinks.Postgres;
using WindOps.MqttService.Ingestion.Sms;

namespace WindOps.MqttService.Ingestion;

public static class IngestionServiceCollectionExtensions
{
    /// <summary>
    /// Registers the full ingestion pipeline. Storage backend and SMS provider are chosen from
    /// configuration, so the client switches from the zero-setup file/logging defaults to their
    /// real PostgreSQL and SMS gateway by editing appsettings only — no code change.
    /// </summary>
    public static IServiceCollection AddWindOpsIngestion(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<MqttOptions>(config.GetSection(MqttOptions.Section));
        services.Configure<PipelineOptions>(config.GetSection(PipelineOptions.Section));
        services.Configure<StorageOptions>(config.GetSection(StorageOptions.Section));
        services.Configure<SmsOptions>(config.GetSection(SmsOptions.Section));
        services.Configure<LicenseOptions>(config.GetSection(LicenseOptions.Section));
        services.Configure<ForwardingOptions>(config.GetSection(ForwardingOptions.Section));

        // License gate first — it must run before any data is processed.
        AddLicensing(services, config);

        AddPipelineCore(services);
        AddForwarding(services, config);

        // Always-file paths: device registry, dead-letter, and the unregistered temp log
        // (the spec requires unregistered devices to go to a temp log file).
        services.AddSingleton<IDeviceRegistry, JsonFileDeviceRegistry>();
        services.AddSingleton<IDeadLetterSink, FileDeadLetterSink>();
        services.AddSingleton<IUnregisteredDeviceLog, FileUnregisteredDeviceLog>();

        AddStorage(services, config);
        AddSms(services, config);

        return services;
    }

    /// <summary>Registers the broker-agnostic core (parser, queue, dispatcher, alerting).</summary>
    public static IServiceCollection AddPipelineCore(this IServiceCollection services)
    {
        services.AddSingleton<MessageParser>();
        services.AddSingleton<PartitionedMessageQueue>();
        services.AddSingleton<StatusChangeDetector>();
        services.AddSingleton<AlertService>();
        services.AddSingleton<MessageDispatcher>();

        // Default to no-op forwarding; AddForwarding replaces this when targets are configured.
        services.TryAddSingleton<ITelemetryForwarder, NullTelemetryForwarder>();
        return services;
    }

    /// <summary>Registers downstream fan-out (customer cloud + SLDC) when enabled with targets.</summary>
    private static void AddForwarding(IServiceCollection services, IConfiguration config)
    {
        var forwarding = config.GetSection(ForwardingOptions.Section).Get<ForwardingOptions>() ?? new ForwardingOptions();

        if (forwarding.Enabled && forwarding.Targets.Any(t => t.Enabled))
        {
            services.AddSingleton<MqttTelemetryForwarder>();
            // Last registration wins for ITelemetryForwarder, overriding the no-op default.
            services.AddSingleton<ITelemetryForwarder>(sp => sp.GetRequiredService<MqttTelemetryForwarder>());
            services.AddHostedService(sp => sp.GetRequiredService<MqttTelemetryForwarder>());
        }
    }

    private static void AddLicensing(IServiceCollection services, IConfiguration config)
    {
        var license = config.GetSection(LicenseOptions.Section).Get<LicenseOptions>() ?? new LicenseOptions();
        services.AddSingleton<ILicenseValidator>(new KeyLicenseValidator(license.Secret));
        services.AddHostedService<LicenseGate>();
    }

    private static void AddStorage(IServiceCollection services, IConfiguration config)
    {
        var storage = config.GetSection(StorageOptions.Section).Get<StorageOptions>() ?? new StorageOptions();

        if (storage.Backend == StorageBackend.Postgres)
        {
            services.AddSingleton(sp =>
            {
                var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<StorageOptions>>().Value;
                return NpgsqlDataSource.Create(opts.Postgres.ConnectionString);
            });
            services.AddHostedService<PostgresSchemaInitializer>();
            services.AddHostedService<PostgresRetentionService>();
            services.AddSingleton<ITelemetrySink, PostgresTelemetrySink>();
            services.AddSingleton<IEventSink, PostgresEventSink>();
        }
        else
        {
            services.AddSingleton<ITelemetrySink, FileTelemetrySink>();
            services.AddSingleton<IEventSink, FileEventSink>();
        }
    }

    private static void AddSms(IServiceCollection services, IConfiguration config)
    {
        var sms = config.GetSection(SmsOptions.Section).Get<SmsOptions>() ?? new SmsOptions();

        if (sms.Provider == SmsProvider.Http)
        {
            services.AddHttpClient();
            services.AddSingleton<ISmsSender, HttpSmsSender>();
        }
        else
        {
            services.AddSingleton<ISmsSender, LoggingSmsSender>();
        }
    }
}
