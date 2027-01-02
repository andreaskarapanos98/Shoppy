using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace Shoppy.Messaging;

public class EventPublisher
{
    private const string ExchangeName = "shoppy.events";
    private static readonly CreateChannelOptions ChannelOptions = new(
        publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);

    private readonly IConnection _connection;

    public EventPublisher(IConnection connection)
    {
        _connection = connection;
    }

    public async Task Publish<TEvent>(TEvent message)
    {
        await Publish(typeof(TEvent).Name, JsonSerializer.Serialize(message));
    }

    public async Task Publish(string eventName, string payload)
    {
        await using var channel = await _connection.CreateChannelAsync(ChannelOptions);
        await channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Direct, durable: true);

        var body = Encoding.UTF8.GetBytes(payload);
        var properties = new BasicProperties { Persistent = true };

        await channel.BasicPublishAsync(ExchangeName, eventName, mandatory: false, properties, body);
    }
}