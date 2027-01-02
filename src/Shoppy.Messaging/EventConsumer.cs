using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Shoppy.Messaging;

public abstract class EventConsumer : BackgroundService
{
    private const string ExchangeName = "shoppy.events";
    private const int MaximumAttempts = 3;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private readonly IConnection _connection;
    private readonly ILogger _logger;

    protected EventConsumer(IConnection connection, ILogger logger)
    {
        _connection = connection;
        _logger = logger;
    }

    // Each consumer fills in these three
    protected abstract string QueueName { get; }
    protected abstract string[] EventNames { get; }
    protected abstract Task Handle(string eventName, ReadOnlyMemory<byte> body);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var channel = await _connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Direct, durable: true);
        await DeclareQueues(channel);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var isHandled = await TryHandle(delivery.RoutingKey, delivery.Body);

            if (isHandled)
            {
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
            }
            else
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
            }
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer);
    }

    private async Task DeclareQueues(IChannel channel)
    {
        var deadLetterQueueName = $"{QueueName}.dead";
        await channel.QueueDeclareAsync(deadLetterQueueName, durable: true, exclusive: false, autoDelete: false);

        var deadLetterSettings = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = "",
            ["x-dead-letter-routing-key"] = deadLetterQueueName
        };
        await channel.QueueDeclareAsync(
            QueueName, durable: true, exclusive: false, autoDelete: false, deadLetterSettings);

        foreach (var eventName in EventNames)
        {
            await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: eventName);
        }
    }

    private async Task<bool> TryHandle(string eventName, ReadOnlyMemory<byte> body)
    {
        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            try
            {
                await Handle(eventName, body);
                return true;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception, "{QueueName}: attempt {Attempt} of {MaximumAttempts} failed",
                    QueueName, attempt, MaximumAttempts);
                await Task.Delay(RetryDelay);
            }
        }

        return false;
    }
}