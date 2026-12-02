using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Wallet.Messaging.Kafka;

namespace Wallet.Messaging.Outbox;

/// <summary>
/// Background worker that sends pending outbox rows to Kafka, oldest first, and marks them processed.
/// Delivery is at-least-once: a crash between "sent" and "marked" sends the row again on restart,
/// which consumers absorb with their inbox. Designed for one instance per service.
/// </summary>
internal sealed partial class OutboxPublisher<TDbContext>(
    IServiceScopeFactory scopeFactory,
    IEventProducer producer,
    TimeProvider timeProvider,
    ILogger<OutboxPublisher<TDbContext>> logger) : BackgroundService
    where TDbContext : DbContext
{
    private const int BatchSize = 20;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var published = 0;
            try
            {
                published = await PublishBatchAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // e.g. the database is unreachable: keep the worker alive and try again on the next tick.
                LogBatchFailed(exception);
            }

            // A full batch means there is probably more waiting, so continue without pausing.
            if (published < BatchSize)
            {
                await Task.Delay(PollInterval, timeProvider, stoppingToken);
            }
        }
    }

    private async Task<int> PublishBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

        var pending = await dbContext.Set<OutboxMessage>()
            .Where(message => message.ProcessedAt == null)
            .OrderBy(message => message.OccurredAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        var published = 0;
        foreach (var message in pending)
        {
            try
            {
                var integrationEvent = EventSerializer.Deserialize(message.Type, message.Payload)
                    ?? throw new InvalidOperationException($"Outbox row has unknown type '{message.Type}' or invalid JSON.");

                await producer.ProduceAsync(message.Topic, message.Key, integrationEvent, cancellationToken);
                message.MarkProcessed(timeProvider.GetUtcNow());
                published++;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                message.MarkFailed(exception.Message);
                LogPublishFailed(exception, message.Id, message.Topic, message.Attempts);
                await dbContext.SaveChangesAsync(cancellationToken);

                // Stop here so later events are never published before this one (keeps the order).
                break;
            }

            // Saved one by one: after a crash, at most one row is published twice.
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return published;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox batch failed")]
    private partial void LogBatchFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not publish outbox message {MessageId} to {Topic} (attempt {Attempts})")]
    private partial void LogPublishFailed(Exception exception, Guid messageId, string topic, int attempts);
}
