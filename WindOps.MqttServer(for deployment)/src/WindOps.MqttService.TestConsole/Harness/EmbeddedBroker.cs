using MQTTnet;
using MQTTnet.Server;

namespace WindOps.MqttService.TestConsole.Harness;

/// <summary>
/// A real in-process MQTT broker (the same MQTTnet server used in the automated end-to-end
/// test). It lets the whole system be exercised on one PC with no Mosquitto install: the
/// service subscribes to it and the test publisher publishes to it, exactly as separate
/// machines would over a network.
/// </summary>
public sealed class EmbeddedBroker : IAsyncDisposable
{
    private readonly int _port;
    private MqttServer? _server;

    public EmbeddedBroker(int port) => _port = port;

    public async Task StartAsync()
    {
        var factory = new MqttFactory();
        _server = factory.CreateMqttServer(new MqttServerOptionsBuilder()
            .WithDefaultEndpoint()
            .WithDefaultEndpointPort(_port)
            .Build());
        await _server.StartAsync();
    }

    public async Task StopAsync()
    {
        if (_server is not null)
        {
            await _server.StopAsync();
            _server.Dispose();
            _server = null;
        }
    }

    public async ValueTask DisposeAsync() => await StopAsync();
}
