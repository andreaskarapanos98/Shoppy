using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Models;
using OrderService.Requests;
using OrderService.Events;
using Shoppy.Messaging;
using System.Text.Json;

namespace OrderService.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly OrderDbContext _dbContext;
    private readonly EventPublisher _eventPublisher;

    public OrdersController(OrderDbContext dbContext, EventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _eventPublisher = eventPublisher;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Order>> GetOrder(int id)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
        {
            return NotFound("Order not found.");
        }

        return Ok(order);
    }

    [HttpPost]
    public async Task<ActionResult<Order>> CreateOrder(CreateOrderRequest request)
    {
        var order = new Order
        {
            CustomerEmail = request.CustomerEmail,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            Items = request.Items
                .Select(i => new OrderItem { ProductId = i.ProductId, Quantity = i.Quantity })
                .ToList()
        };

                await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();

        var items = order.Items
            .Select(i => new OrderCreatedItem(i.ProductId, i.Quantity))
            .ToList();
        var orderCreated = new OrderCreated(Guid.NewGuid(), order.Id, items);

        _dbContext.OutboxMessages.Add(new OutboxMessage
        {
            EventName = nameof(OrderCreated),
            Payload = JsonSerializer.Serialize(orderCreated)
        });
        await _dbContext.SaveChangesAsync();

        await transaction.CommitAsync();

        await _eventPublisher.Publish(orderCreated);

        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, order);
    }

}