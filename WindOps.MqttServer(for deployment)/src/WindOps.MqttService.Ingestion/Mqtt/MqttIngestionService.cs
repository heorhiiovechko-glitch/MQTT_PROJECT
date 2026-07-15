using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Extensions.ManagedClient;
using MQTTnet.Protocol;
using WindOps.MqttService.Ingestion.Configuration;
using WindOps.MqttService.Ingestion.Pipeline;

namespace WindOps.MqttService.Ingestion.Mqtt;

/// <summary>
/// Subscribes to the broker (TLS, QoS 1, auto-reconnect via the managed client — spec
/// Section 2) and hands every received payload to the partitioned queue. Receiving and
/// processing are decoupled so a slow sink never blocks the network connection.
/// The device is publisher-only; this service only subscribes.
/// </summary>
public sealed class MqttIngestionService : BackgroundService
{
    private readonly MqttOptions _options;
    private readonly PartitionedMessageQueue _queue;
    private readonly ILogger<MqttIngestionService> _logger;
    private IManagedMqttClient? _client;

    public MqttIngestionService(
        IOptions<MqttOptions> options,
        PartitionedMessageQueue queue,
        ILogger<MqttIngestionService> logger)
    {
        _options = options.Value;
        _queue = queue;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new MqttFactory();
        _client = factory.CreateManagedMqttClient();
        _client.ApplicationMessageReceivedAsync += e => OnMessageAsync(e, stoppingToken);
        _client.ConnectedAsync += _ =>
        {
            _logger.LogInformation("Connected to broker {Host}:{Port}.", _options.Host, _options.Port);
            return Task.CompletedTask;
        };
        _client.DisconnectedAsync += e =>
        {
            _logger.LogWarning("Disconnected from broker: {Reason}", e.ReasonString ?? e.Exception?.Message);
            return Task.CompletedTask;
        };

        await _client.StartAsync(BuildManagedOptions());

        // Distinct: the configuration binder appends bound array values onto the property's
        // default array rather than replacing it, so the two configured filters would otherwise
        // arrive doubled. De-duplicate so we subscribe (and log) each topic exactly once.
        var topics = _options.TopicFilters
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var filters = topics
            .Select(t => new MqttTopicFilterBuilder()
                .WithTopic(t)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build())
            .ToList();
        await _client.SubscribeAsync(filters);
        _logger.LogInformation("Subscribed to: {Topics}", string.Join(", ", topics));

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) { /* shutting down */ }
    }

    private async Task OnMessageAsync(MqttApplicationMessageReceivedEventArgs e, CancellationToken ct)
    {
        // Copy the payload: the broker client reuses its receive buffers after this callback.
        var payload = e.ApplicationMessage.PayloadSegment.ToArray();
        var message = new InboundMessage(e.ApplicationMessage.Topic, payload, DateTimeOffset.UtcNow);

        try
        {
            await _queue.EnqueueAsync(message, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // shutting down — message will be redelivered by QoS 1 on reconnect
        }
    }

    private ManagedMqttClientOptions BuildManagedOptions()
    {
        var clientBuilder = new MqttClientOptionsBuilder()
            .WithTcpServer(_options.Host, _options.Port)
            .WithClientId(_options.ClientId)
            .WithKeepAlivePeriod(TimeSpan.FromSeconds(_options.KeepAliveSeconds))
            .WithCleanSession();

        if (!string.IsNullOrEmpty(_options.Username))
            clientBuilder.WithCredentials(_options.Username, _options.Password);

        if (_options.UseTls)
        {
            clientBuilder.WithTlsOptions(o =>
            {
                o.UseTls();
                if (_options.AllowUntrustedCertificates)
                    o.WithCertificateValidationHandler(_ => true);
            });
        }

        return new ManagedMqttClientOptionsBuilder()
            .WithClientOptions(clientBuilder.Build())
            .WithAutoReconnectDelay(TimeSpan.FromSeconds(_options.ReconnectDelaySeconds))
            .Build();
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_client is not null)
            await _client.StopAsync();
        await base.StopAsync(cancellationToken);
        _client?.Dispose();
    }
}
