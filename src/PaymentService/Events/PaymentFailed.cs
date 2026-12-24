namespace PaymentService.Events;

public record PaymentFailed(Guid EventId, int OrderId, string Reason);