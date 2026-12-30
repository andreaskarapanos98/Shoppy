using System.Text.Json;
using NotificationService.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationService.Messaging;

public class OrderStatusChangedConsumer : BackgroundService
{
    private const string ExchangeName = "shoppy.events";
    private const string QueueName = "notification.order-status-changed";

    private readonly IConnection _connection;
    private readonly ILogger<OrderStatusChangedConsumer> _logger;

    public OrderStatusChangedConsumer(IConnection connection, ILogger<OrderStatusChangedConsumer> logger)
    {
        _connection = connection;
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
            SendEmail(order);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer);
    }

    private void SendEmail(OrderStatusChanged order)
    {
        var message = GetMessage(order.Status);

        _logger.LogInformation(
            "Email to {CustomerEmail}: order {OrderId}. {Message}", order.CustomerEmail, order.OrderId, message);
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