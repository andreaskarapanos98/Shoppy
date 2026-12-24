namespace InventoryService.Events;

public record OrderCreated(Guid EventId, int OrderId, List<OrderCreatedItem> Items);

public record OrderCreatedItem(int ProductId, int Quantity);
