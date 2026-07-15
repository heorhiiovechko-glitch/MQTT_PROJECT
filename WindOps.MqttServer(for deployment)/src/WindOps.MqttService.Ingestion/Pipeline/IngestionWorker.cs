using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WindOps.MqttService.Ingestion.Pipeline;

/// <summary>
/// Runs one processing loop per queue shard. Each loop preserves per-device ordering;
/// shards run in parallel. A poison message is logged and skipped — it never stalls the shard.
/// </summary>
public sealed class IngestionWorker : BackgroundService
{
    private readonly PartitionedMessageQueue _queue;
    private readonly MessageDispatcher _dispatcher;
    private readonly ILogger<IngestionWorker> _logger;

    public IngestionWorker(
        PartitionedMessageQueue queue,
        MessageDispatcher dispatcher,
        ILogger<IngestionWorker> logger)
    {
        _queue = queue;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var loops = Enumerable.Range(0, _queue.ShardCount)
            .Select(shard => ProcessShardAsync(shard, stoppingToken))
            .ToArray();
        return Task.WhenAll(loops);
    }

    private async Task ProcessShardAsync(int shard, CancellationToken ct)
    {
        try
        {
            await foreach (var message in _queue.ReaderFor(shard).ReadAllAsync(ct))
            {
                try
                {
                    await _dispatcher.DispatchAsync(message, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unhandled error processing message on {Topic} (shard {Shard}).",
                        message.Topic, shard);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // normal shutdown
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _queue.Complete(); // let shards drain, then exit
        return base.StopAsync(cancellationToken);
    }
}
