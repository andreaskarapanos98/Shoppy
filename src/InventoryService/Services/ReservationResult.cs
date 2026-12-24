namespace InventoryService.Services;

public record ReservationResult(bool IsReserved, decimal Total, string Reason);