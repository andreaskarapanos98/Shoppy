using System.ComponentModel.DataAnnotations;

namespace OrderService.Requests;

public class CreateOrderRequest
{
    [EmailAddress]
    public required string CustomerEmail { get; set; }

    [MinLength(1)]
    public required List<OrderItemRequest> Items { get; set; }
}