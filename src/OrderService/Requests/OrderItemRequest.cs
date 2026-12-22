using System.ComponentModel.DataAnnotations;

namespace OrderService.Requests;

public class OrderItemRequest
{
    public int ProductId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; }
}