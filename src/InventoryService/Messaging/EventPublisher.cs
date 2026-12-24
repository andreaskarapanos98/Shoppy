using System.Text.Json;
using RabbitMQ.Client;

namespace InventoryService.Messaging;

public class EventPublisher
{
    private const string ExchangeName = "shoppy.events";

    private readonly IConnection _connection;

    public EventPublisher(IConnection connection)
    {
        _connection = connection;
    }

    public async Task Publish<TEvent>(TEvent message)
    {
        await using var channel = await _connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Direct, durable: true);

        var eventName = typeof(TEvent).Name;
        var body = JsonSerializer.SerializeToUtf8Bytes(message);
        var properties = new BasicProperties { Persistent = true };

        await channel.BasicPublishAsync(ExchangeName, eventName, mandatory: false, properties, body);
    }
}