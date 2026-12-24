using System.Text.Json;
using PaymentService.Events;
using PaymentService.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PaymentService.Messaging;

public class InventoryReservedConsumer : BackgroundService
{
    private const string ExchangeName = "shoppy.events";
    private const string QueueName = "payment.inventory-reserved";

    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<InventoryReservedConsumer> _logger;

    public InventoryReservedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        ILogger<InventoryReservedConsumer> logger)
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
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: nameof(InventoryReserved));

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var reservation = JsonSerializer.Deserialize<InventoryReserved>(delivery.Body.Span)!;
            await HandleReservation(reservation);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer);
    }

    private async Task HandleReservation(InventoryReserved reservation)
    {
        using var scope = _scopeFactory.CreateScope();
        var paymentProcessor = scope.ServiceProvider.GetRequiredService<PaymentProcessor>();

        var payment = await paymentProcessor.ProcessPayment(reservation.OrderId, reservation.Total);

        _logger.LogInformation(
            "Order {OrderId}: payment of {Amount} {Status}", payment.OrderId, payment.Amount, payment.Status);
    }
}