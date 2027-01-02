using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Events;
using NotificationService.Models;
using RabbitMQ.Client;
using Shoppy.Messaging;

namespace NotificationService.Messaging;

public class OrderStatusChangedConsumer : EventConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrderStatusChangedConsumer> _logger;

    public OrderStatusChangedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        ILogger<OrderStatusChangedConsumer> logger) : base(connection, logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override string QueueName => "notification.order-status-changed";
    protected override string[] EventNames => [nameof(OrderStatusChanged)];

    protected override async Task Handle(string eventName, ReadOnlyMemory<byte> body)
    {
        var order = JsonSerializer.Deserialize<OrderStatusChanged>(body.Span)!;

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