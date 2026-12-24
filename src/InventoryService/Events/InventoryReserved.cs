namespace InventoryService.Events;

public record InventoryReserved(Guid EventId, int OrderId, decimal Total);