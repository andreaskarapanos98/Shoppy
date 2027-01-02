using System.Text.Json;
using InventoryService.Events;
using InventoryService.Services;
using RabbitMQ.Client;
using Shoppy.Messaging;

namespace InventoryService.Messaging;

public class OrderCreatedConsumer : EventConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventPublisher _eventPublisher;
    private readonly ILogger<OrderCreatedConsumer> _logger;

    public OrderCreatedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        EventPublisher eventPublisher,
        ILogger<OrderCreatedConsumer> logger) : base(connection, logger)
    {
        _scopeFactory = scopeFactory;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    protected override string QueueName => "inventory.order-created";
    protected override string[] EventNames => [nameof(OrderCreated)];

    protected override async Task Handle(string eventName, ReadOnlyMemory<byte> body)
    {
        var order = JsonSerializer.Deserialize<OrderCreated>(body.Span)!;
        using var scope = _scopeFactory.CreateScope();
        var stockService = scope.ServiceProvider.GetRequiredService<StockService>();

        var result = await stockService.ReserveStock(order.OrderId, order.Items);

        if (result.IsReserved)
        {
            _logger.LogInformation("Order {OrderId}: stock reserved, total {Total}", order.OrderId, result.Total);
            await _eventPublisher.Publish(new InventoryReserved(Guid.NewGuid(), order.OrderId, result.Total));
        }
        else
        {
            _logger.LogInformation("Order {OrderId}: rejected. {Reason}", order.OrderId, result.Reason);
            await _eventPublisher.Publish(new InventoryRejected(Guid.NewGuid(), order.OrderId, result.Reason));
        }
    }
}