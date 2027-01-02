using System.Text.Json;
using InventoryService.Events;
using InventoryService.Services;
using RabbitMQ.Client;
using Shoppy.Messaging;

namespace InventoryService.Messaging;

public class PaymentFailedConsumer : EventConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PaymentFailedConsumer> _logger;

    public PaymentFailedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        ILogger<PaymentFailedConsumer> logger) : base(connection, logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override string QueueName => "inventory.payment-failed";
    protected override string[] EventNames => [nameof(PaymentFailed)];

    protected override async Task Handle(string eventName, ReadOnlyMemory<byte> body)
    {
        var payment = JsonSerializer.Deserialize<PaymentFailed>(body.Span)!;

        using var scope = _scopeFactory.CreateScope();
        var stockService = scope.ServiceProvider.GetRequiredService<StockService>();

        await stockService.ReleaseStock(payment.OrderId);

        _logger.LogInformation("Order {OrderId}: stock released", payment.OrderId);
    }
}