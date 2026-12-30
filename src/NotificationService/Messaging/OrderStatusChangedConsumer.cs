using System.Text.Json;
using NotificationService.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using NotificationService.Data;
using NotificationService.Models;
using Microsoft.EntityFrameworkCore;

namespace NotificationService.Messaging;

public class OrderStatusChangedConsumer : BackgroundService
{
    private const string ExchangeName = "shoppy.events";
    private const string QueueName = "notification.order-status-changed";

    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrderStatusChangedConsumer> _logger;

    public OrderStatusChangedConsumer(IConnection connection, IServiceScopeFactory scopeFactory, ILogger<OrderStatusChangedConsumer> logger)
    {
        _connection = connection;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var channel = await _connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Direct, durable: true);
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: nameof(OrderStatusChanged));

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var order = JsonSerializer.Deserialize<OrderStatusChanged>(delivery.Body.Span)!;
            await HandleStatusChange(order);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer);
    }

    private async Task HandleStatusChange(OrderStatusChanged order)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();

        var alreadySent = await dbContext.Notifications
            .AnyAsync(n => n.OrderId == order.OrderId && n.Status == order.Status);

        if (alreadySent)
        {
            _logger.LogInformation(
                "Order {OrderId}: {Status} email was already sent, skipping...", order.OrderId, order.Status);
            return;
        }

        var notification = new Notification
        {
            OrderId = order.OrderId,
            CustomerEmail = order.CustomerEmail,
            Status = order.Status,
            Message = GetMessage(order.Status),
            SentAt = DateTime.UtcNow
        };

        SendEmail(notification);

        dbContext.Notifications.Add(notification);
        await dbContext.SaveChangesAsync();
    }

    private void SendEmail(Notification notification)
    {
        _logger.LogInformation(
            "Email to {CustomerEmail}: order {OrderId}. {Message}",
            notification.CustomerEmail, notification.OrderId, notification.Message);
    }

    private static string GetMessage(string status)
    {
        return status switch
        {
            "StockReserved" => "Your products are reserved. We are processing your payment.",
            "Confirmed" => "Your payment was successful. Thank you for your order!",
            "Rejected" => "Sorry, we could not reserve your products.",
            "Cancelled" => "Your payment failed, so we cancelled your order.",
            _ => throw new InvalidOperationException($"Unknown status: {status}")
        };
    }
}