using System.Text.Json;
using PaymentService.Events;
using PaymentService.Models;
using PaymentService.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PaymentService.Messaging;

public class InventoryReservedConsumer : BackgroundService
{
    private const string ExchangeName = "shoppy.events";
    private const string QueueName = "payment.inventory-reserved";
    private const string DeadLetterQueueName = "payment.inventory-reserved.dead";
    private const int MaximumAttempts = 3;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
    private readonly IConnection _connection;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventPublisher _eventPublisher;
    private readonly ILogger<InventoryReservedConsumer> _logger;

    public InventoryReservedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        EventPublisher eventPublisher,
        ILogger<InventoryReservedConsumer> logger)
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
        await channel.QueueDeclareAsync(DeadLetterQueueName, durable: true, exclusive: false, autoDelete: false);

        var deadLetterSettings = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = "",
            ["x-dead-letter-routing-key"] = DeadLetterQueueName
        };
        await channel.QueueDeclareAsync(
            QueueName, durable: true, exclusive: false, autoDelete: false, deadLetterSettings);
        await channel.QueueBindAsync(QueueName, ExchangeName, routingKey: nameof(InventoryReserved));

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var isHandled = await TryHandle(delivery.Body);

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

    private async Task<bool> TryHandle(ReadOnlyMemory<byte> body)
    {
        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            try
            {
                var reservation = JsonSerializer.Deserialize<InventoryReserved>(body.Span)!;
                await HandleReservation(reservation);
                return true;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception, "Attempt {Attempt} of {MaximumAttempts} failed", attempt, MaximumAttempts);
                await Task.Delay(RetryDelay);
            }
        }

        return false;
    }

    private async Task HandleReservation(InventoryReserved reservation)
    {
        using var scope = _scopeFactory.CreateScope();
        var paymentProcessor = scope.ServiceProvider.GetRequiredService<PaymentProcessor>();

        var payment = await paymentProcessor.ProcessPayment(reservation.OrderId, reservation.Total);

        _logger.LogInformation(
            "Order {OrderId}: payment of {Amount} {Status}", payment.OrderId, payment.Amount, payment.Status);

        if (payment.Status == PaymentStatus.Completed)
        {
            await _eventPublisher.Publish(new PaymentCompleted(Guid.NewGuid(), payment.OrderId));
        }
        else
        {
            await _eventPublisher.Publish(new PaymentFailed(Guid.NewGuid(), payment.OrderId, "Payment was declined."));
        }
    }
}