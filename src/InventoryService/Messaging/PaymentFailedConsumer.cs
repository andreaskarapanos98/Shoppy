using System.Text.Json;
using InventoryService.Events;
using InventoryService.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace InventoryService.Messaging;

public class PaymentFailedConsumer : BackgroundService
{
    private const string ExchangeName = "shoppy.events";
    private const string QueueName = "inventory.payment-failed";

    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PaymentFailedConsumer> _logger;

    public PaymentFailedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        ILogger<PaymentFailedConsumer> logger)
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
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: nameof(PaymentFailed));

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var payment = JsonSerializer.Deserialize<PaymentFailed>(delivery.Body.Span)!;
            await HandlePaymentFailed(payment);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer);
    }

    private async Task HandlePaymentFailed(PaymentFailed payment)
    {
        using var scope = _scopeFactory.CreateScope();
        var stockService = scope.ServiceProvider.GetRequiredService<StockService>();

        await stockService.ReleaseStock(payment.OrderId);

        _logger.LogInformation("Order {OrderId}: stock released", payment.OrderId);
    }
}