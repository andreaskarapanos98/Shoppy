using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Events;
using OrderService.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderService.Messaging;

public class OrderStatusConsumer : BackgroundService
{
    private const string ExchangeName = "shoppy.events";
    private const string QueueName = "order.status-updates";

    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventPublisher _eventPublisher;
    private readonly ILogger<OrderStatusConsumer> _logger;

    public OrderStatusConsumer(IConnection connection, IServiceScopeFactory scopeFactory, EventPublisher eventPublisher, ILogger<OrderStatusConsumer> logger)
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
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: "InventoryReserved");
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: "InventoryRejected");
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: "PaymentCompleted");
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: "PaymentFailed");

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var update = JsonSerializer.Deserialize<OrderUpdate>(delivery.Body.Span)!;
            var newStatus = GetNewStatus(delivery.RoutingKey);

            await UpdateStatus(update.OrderId, newStatus);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer);
    }

    private static OrderStatus GetNewStatus(string eventName)
    {
        return eventName switch
        {
            "InventoryReserved" => OrderStatus.StockReserved,
            "InventoryRejected" => OrderStatus.Rejected,
            "PaymentCompleted" => OrderStatus.Confirmed,
            "PaymentFailed" => OrderStatus.Cancelled,
            _ => throw new InvalidOperationException($"Unknown event: {eventName}")
        };
    }

    private async Task UpdateStatus(int orderId, OrderStatus newStatus)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var order = await dbContext.Orders.SingleAsync(o => o.Id == orderId);

        if (IsFinal(order.Status) && order.Status != newStatus)
        {
            _logger.LogInformation(
                "Order {OrderId} is already {Status}, ignoring {NewStatus}", order.Id, order.Status, newStatus);
            return;
        }

        order.Status = newStatus;
        await dbContext.SaveChangesAsync();

        await _eventPublisher.Publish(new OrderStatusChanged(
            Guid.NewGuid(), order.Id, order.CustomerEmail, order.Status.ToString()));
    }

    private static bool IsFinal(OrderStatus status)
    {
        return status is OrderStatus.Confirmed or OrderStatus.Rejected or OrderStatus.Cancelled;
    }
}