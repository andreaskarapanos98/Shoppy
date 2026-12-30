namespace NotificationService.Models;

public class Notification
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public required string CustomerEmail { get; set; }
    public required string Status { get; set; }
    public required string Message { get; set; }
    public DateTime SentAt { get; set; }
}