using System.Threading.Channels;
using Microsoft.Extensions.Options;
using WindOps.MqttService.Ingestion.Configuration;

namespace WindOps.MqttService.Ingestion.Pipeline;

/// <summary>A raw message as received from the broker, stamped at arrival time.</summary>
public sealed record InboundMessage(string Topic, ReadOnlyMemory<byte> Payload, DateTimeOffset ReceivedUtc);

/// <summary>
/// Bounded, partitioned hand-off between the MQTT receive callback and the processing
/// workers. Messages are sharded by IMEI so each device's messages are processed strictly
/// in order (required for correct status-change detection), while different devices are
/// processed in parallel. Bounded capacity applies backpressure instead of growing memory
/// when a burst outpaces the sinks.
/// </summary>
public sealed class PartitionedMessageQueue
{
    private readonly Channel<InboundMessage>[] _shards;

    public PartitionedMessageQueue(IOptions<PipelineOptions> options)
    {
        int shardCount = Math.Max(1, options.Value.Shards);
        _shards = new Channel<InboundMessage>[shardCount];
        for (int i = 0; i < shardCount; i++)
        {
            _shards[i] = Channel.CreateBounded<InboundMessage>(new BoundedChannelOptions(
                Math.Max(1, options.Value.QueueCapacityPerShard))
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,   // one worker per shard
                SingleWriter = false,  // MQTT callbacks may arrive concurrently
            });
        }
    }

    public int ShardCount => _shards.Length;

    public ValueTask EnqueueAsync(InboundMessage message, CancellationToken ct)
    {
        string key = MessageDispatcher.ImeiFromTopic(message.Topic) ?? message.Topic;
        return _shards[ShardFor(key)].Writer.WriteAsync(message, ct);
    }

    public ChannelReader<InboundMessage> ReaderFor(int shard) => _shards[shard].Reader;

    /// <summary>Signals shutdown: workers drain what is queued, then stop.</summary>
    public void Complete()
    {
        foreach (var shard in _shards)
            shard.Writer.TryComplete();
    }

    private int ShardFor(string key) =>
        (StringComparer.Ordinal.GetHashCode(key) & int.MaxValue) % _shards.Length;
}
