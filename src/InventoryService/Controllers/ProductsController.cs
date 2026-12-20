using InventoryService.Data;
using InventoryService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryService.Requests;

namespace InventoryService.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly InventoryDbContext _dbContext;

    public ProductsController(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<Product>>> GetProducts()
    {
        var products = await _dbContext.Products.OrderBy(p => p.Id).ToListAsync();

        return Ok(products);
    }

    [HttpPost("{id}/reserve")]
    public async Task<ActionResult> ReserveStock(int id, ReserveStockRequest request)
    {
        var product = await _dbContext.Products.FindAsync(id);

        if (product is null)
        {
            return NotFound("Product not found.");
        }

        var updatedRows = await _dbContext.Products
            .Where(p => p.Id == id && p.Stock >= request.Quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Stock, p => p.Stock - request.Quantity));

        if (updatedRows == 0)
        {
            return Conflict("Not enough stock.");
        }

        return NoContent();
    }
}