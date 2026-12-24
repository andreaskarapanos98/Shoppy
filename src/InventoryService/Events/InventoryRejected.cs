namespace InventoryService.Events;

public record InventoryRejected(Guid EventId, int OrderId, string Reason);