using InventoryService.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Data;

public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<HandledOrder> HandledOrders => Set<HandledOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HandledOrder>()
            .HasIndex(p => p.OrderId)
            .IsUnique();

        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Keyboard", Price = 49.99m, Stock = 10 },
            new Product { Id = 2, Name = "Mouse", Price = 19.99m, Stock = 25 },
            new Product { Id = 3, Name = "Laptop", Price = 1200.00m, Stock = 5 });
    }
}