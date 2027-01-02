namespace OrderService.Models;

public class OutboxMessage
{
    public int Id { get; set; }
    public required string EventName { get; set; }
    public required string Payload { get; set; }
    public DateTime? SentAt { get; set; }
}