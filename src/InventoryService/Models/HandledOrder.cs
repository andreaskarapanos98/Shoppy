namespace InventoryService.Models;

public class HandledOrder
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public bool IsReserved { get; set; }
    public decimal Total { get; set; }
    public required string Reason { get; set; }
}