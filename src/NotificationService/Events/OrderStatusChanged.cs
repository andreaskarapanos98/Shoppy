namespace NotificationService.Events;

public record OrderStatusChanged(Guid EventId, int OrderId, string CustomerEmail, string Status);