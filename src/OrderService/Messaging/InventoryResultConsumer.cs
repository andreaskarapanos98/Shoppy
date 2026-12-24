using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Events;
using OrderService.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderService.Messaging;

public class InventoryResultConsumer : BackgroundService
{
    private const string ExchangeName = "shoppy.events";
    private const string QueueName = "order.inventory-results";

    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;

    public InventoryResultConsumer(IConnection connection, IServiceScopeFactory scopeFactory)
    {
        _connection = connection;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var channel = await _connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Direct, durable: true);
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: "InventoryReserved");
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: "InventoryRejected");

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var result = JsonSerializer.Deserialize<InventoryResult>(delivery.Body.Span)!;
            var newStatus = delivery.RoutingKey == "InventoryReserved"
                ? OrderStatus.StockReserved
                : OrderStatus.Rejected;

            await UpdateStatus(result.OrderId, newStatus);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer);
    }

    private async Task UpdateStatus(int orderId, OrderStatus newStatus)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        await dbContext.Orders
            .Where(o => o.Id == orderId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.Status, newStatus));
    }
}