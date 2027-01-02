using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using Shoppy.Messaging;

namespace OrderService.Messaging;

public class OutboxSender : BackgroundService
{
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventPublisher _eventPublisher;
    private readonly ILogger<OutboxSender> _logger;

    public OutboxSender(
        IServiceScopeFactory scopeFactory, EventPublisher eventPublisher, ILogger<OutboxSender> logger)
    {
        _scopeFactory = scopeFactory;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SendWaitingMessages();
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Could not send the outbox messages, trying again soon");
            }

            await Task.Delay(Delay, stoppingToken);
        }
    }

    private async Task SendWaitingMessages()
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var messages = await dbContext.OutboxMessages
            .Where(m => m.SentAt == null)
            .OrderBy(m => m.Id)
            .ToListAsync();

        foreach (var message in messages)
        {
            await _eventPublisher.Publish(message.EventName, message.Payload);

            message.SentAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();

            _logger.LogInformation("Outbox message {Id}: {EventName} sent", message.Id, message.EventName);
        }
    }
}