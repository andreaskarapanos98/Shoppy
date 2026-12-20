namespace OrderService.Models;

public enum OrderStatus
{
    Pending,
    StockReserved,
    Confirmed,
    Rejected,
    Cancelled
}