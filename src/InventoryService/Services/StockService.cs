using InventoryService.Data;
using InventoryService.Events;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Services;

public class StockService
{
    private readonly InventoryDbContext _dbContext;

    public StockService(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ReservationResult> ReserveStock(List<OrderCreatedItem> items)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        foreach (var item in items)
        {
            var updatedRows = await _dbContext.Products
                .Where(p => p.Id == item.ProductId && p.Stock >= item.Quantity)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Stock, p => p.Stock - item.Quantity));

            if (updatedRows == 0)
            {
                await transaction.RollbackAsync();
                var reason = await GetRejectionReason(item.ProductId);
                return new ReservationResult(false, reason);
            }
        }

        await transaction.CommitAsync();
        return new ReservationResult(true, "");
    }

    private async Task<string> GetRejectionReason(int productId)
    {
        var productExists = await _dbContext.Products.AnyAsync(p => p.Id == productId);

        return productExists
            ? $"Not enough stock for product {productId}."
            : $"Product {productId} does not exist.";
    }
}