using System.Text.Json;
using InventoryService.Events;
using InventoryService.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shoppy.Messaging;

namespace InventoryService.Messaging;

public class OrderCreatedConsumer : BackgroundService
{
    private const string ExchangeName = "shoppy.events";
    private const string QueueName = "inventory.order-created";

    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventPublisher _eventPublisher;
    private readonly ILogger<OrderCreatedConsumer> _logger;

    public OrderCreatedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        EventPublisher eventPublisher,
        ILogger<OrderCreatedConsumer> logger)
    {
        _connection = connection;
        _scopeFactory = scopeFactory;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var channel = await _connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Direct, durable: true);
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: nameof(OrderCreated));

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var order = JsonSerializer.Deserialize<OrderCreated>(delivery.Body.Span)!;
            await HandleOrder(order);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer);
    }

    private async Task HandleOrder(OrderCreated order)
    {
        using var scope = _scopeFactory.CreateScope();
        var stockService = scope.ServiceProvider.GetRequiredService<StockService>();

        var result = await stockService.ReserveStock(order.OrderId, order.Items);

        if (result.IsReserved)
        {
            _logger.LogInformation("Order {OrderId}: stock reserved, total {Total}", order.OrderId, result.Total);
            await _eventPublisher.Publish(new InventoryReserved(Guid.NewGuid(), order.OrderId, result.Total));
        }
        else
        {
            _logger.LogInformation("Order {OrderId}: rejected. {Reason}", order.OrderId, result.Reason);
            await _eventPublisher.Publish(new InventoryRejected(Guid.NewGuid(), order.OrderId, result.Reason));
        }
    }
}