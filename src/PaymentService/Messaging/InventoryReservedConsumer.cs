using System.Text.Json;
using PaymentService.Events;
using PaymentService.Models;
using PaymentService.Services;
using RabbitMQ.Client;
using Shoppy.Messaging;

namespace PaymentService.Messaging;

public class InventoryReservedConsumer : EventConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventPublisher _eventPublisher;
    private readonly ILogger<InventoryReservedConsumer> _logger;

    public InventoryReservedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        EventPublisher eventPublisher,
        ILogger<InventoryReservedConsumer> logger) : base(connection, logger)
    {
        _scopeFactory = scopeFactory;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    protected override string QueueName => "payment.inventory-reserved";
    protected override string[] EventNames => [nameof(InventoryReserved)];

    protected override async Task Handle(string eventName, ReadOnlyMemory<byte> body)
    {
        var reservation = JsonSerializer.Deserialize<InventoryReserved>(body.Span)!;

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