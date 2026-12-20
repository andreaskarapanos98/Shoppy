using System.ComponentModel.DataAnnotations;

namespace InventoryService.Requests;

public class ReserveStockRequest
{
    [Range(1, 100)]
    public int Quantity { get; set; }
}