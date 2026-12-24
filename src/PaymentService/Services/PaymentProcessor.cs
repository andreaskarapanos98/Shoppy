using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Services;

public class PaymentProcessor
{
    private const decimal MaximumAmount = 1000;

    private readonly PaymentDbContext _dbContext;

    public PaymentProcessor(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Payment> ProcessPayment(int orderId, decimal amount)
    {
        var payment = new Payment
        {
            OrderId = orderId,
            Amount = amount,
            Status = amount <= MaximumAmount ? PaymentStatus.Completed : PaymentStatus.Failed,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Payments.Add(payment);
        await _dbContext.SaveChangesAsync();

        return payment;
    }
}