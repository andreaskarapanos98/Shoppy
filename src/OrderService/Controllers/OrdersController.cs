using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Models;
using OrderService.Requests;
using OrderService.Clients;

namespace OrderService.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly OrderDbContext _dbContext;
    private readonly InventoryClient _inventoryClient;

    public OrdersController(OrderDbContext dbContext, InventoryClient inventoryClient)
    {
        _dbContext = dbContext;
        _inventoryClient = inventoryClient;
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

        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();

        var stockReserved = await ReserveStock(order);
        order.Status = stockReserved ? OrderStatus.StockReserved : OrderStatus.Rejected;
        await _dbContext.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, order);
    }

    private async Task<bool> ReserveStock(Order order)
    {
        foreach (var item in order.Items)
        {
            var reserved = await _inventoryClient.ReserveStock(item.ProductId, item.Quantity);

            if (!reserved)
            {
                return false;
            }
        }

        return true;
    }

}