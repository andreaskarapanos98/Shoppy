using InventoryService.Models;
using Microsoft.AspNetCore.Mvc;

namespace InventoryService.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private static readonly List<Product> Products =
    [
        new Product { Id = 1, Name = "Keyboard", Price = 49.99m, Stock = 10 },
        new Product { Id = 2, Name = "Mouse", Price = 19.99m, Stock = 25 },
        new Product { Id = 3, Name = "Laptop", Price = 1200.00m, Stock = 5 }
    ];

    [HttpGet]
    public ActionResult<List<Product>> GetProducts()
    {
        return Ok(Products);
    }
}