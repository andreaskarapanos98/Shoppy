using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Events;
using OrderService.Models;
using RabbitMQ.Client;
using Shoppy.Messaging;

namespace OrderService.Messaging;

public class OrderStatusConsumer : EventConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventPublisher _eventPublisher;
    private readonly ILogger<OrderStatusConsumer> _logger;

    public OrderStatusConsumer(IConnection connection, IServiceScopeFactory scopeFactory, EventPublisher eventPublisher, ILogger<OrderStatusConsumer> logger) : base(connection, logger)
    {
        _scopeFactory = scopeFactory;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }
    protected override string QueueName => "order.status-updates";
    protected override string[] EventNames =>
        ["InventoryReserved", "InventoryRejected", "PaymentCompleted", "PaymentFailed"];


    protected override async Task Handle(string eventName, ReadOnlyMemory<byte> body)
    {
        var update = JsonSerializer.Deserialize<OrderUpdate>(body.Span)!;
        var newStatus = GetNewStatus(eventName);

        await UpdateStatus(update.OrderId, newStatus);
    }

    private static OrderStatus GetNewStatus(string eventName)
    {
        return eventName switch
        {
            "InventoryReserved" => OrderStatus.StockReserved,
            "InventoryRejected" => OrderStatus.Rejected,
            "PaymentCompleted" => OrderStatus.Confirmed,
            "PaymentFailed" => OrderStatus.Cancelled,
            _ => throw new InvalidOperationException($"Unknown event: {eventName}")
        };
    }

    private async Task UpdateStatus(int orderId, OrderStatus newStatus)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var order = await dbContext.Orders.SingleAsync(o => o.Id == orderId);

        if (IsFinal(order.Status) && order.Status != newStatus)
        {
            _logger.LogInformation(
                "Order {OrderId} is already {Status}, ignoring {NewStatus}", order.Id, order.Status, newStatus);
            return;
        }

        order.Status = newStatus;
        await dbContext.SaveChangesAsync();

        await _eventPublisher.Publish(new OrderStatusChanged(
            Guid.NewGuid(), order.Id, order.CustomerEmail, order.Status.ToString()));
    }

    private static bool IsFinal(OrderStatus status)
    {
        return status is OrderStatus.Confirmed or OrderStatus.Rejected or OrderStatus.Cancelled;
    }
}