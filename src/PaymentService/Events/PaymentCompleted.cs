namespace PaymentService.Events;

public record PaymentCompleted(Guid EventId, int OrderId);