using System.Text;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Wallet.Contracts;
using Wallet.Messaging.Inbox;
using Wallet.Messaging.Kafka;

namespace Wallet.Messaging.Consumers;

/// <summary>
/// Reads the subscribed topics and hands each event to its handlers, one message at a time per service.
/// The offset is committed only after the message was handled (or dead-lettered), so a crash re-reads it and the
/// inbox skips what was already done. A message that cannot be read, or keeps failing, goes to "&lt;topic&gt;.dlq"
/// so it never blocks the messages behind it.
/// </summary>
internal sealed partial class KafkaConsumer<TDbContext>(
    IServiceScopeFactory scopeFactory,
    IEnumerable<EventSubscription> subscriptions,
    KafkaConsumerSettings settings,
    IOptions<KafkaOptions> options,
    TimeProvider timeProvider,
    ILogger<KafkaConsumer<TDbContext>> logger) : BackgroundService
    where TDbContext : DbContext
{
    private const int MaxAttempts = 5;
    private readonly List<EventSubscription> _subscriptions = subscriptions.ToList();

    // Consume() blocks its thread, so the loop runs on its own thread instead of holding up the app's startup.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => ConsumeAsync(stoppingToken), stoppingToken);

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        var topics = _subscriptions.Select(subscription => subscription.Topic).Distinct().ToList();
        if (topics.Count == 0)
        {
            return;
        }

        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            GroupId = settings.GroupId,
            // Offsets are committed by hand, after the message was handled.
            EnableAutoCommit = false,
            // A new group starts at the oldest message, so events published before the first start are not missed.
            AutoOffsetReset = AutoOffsetReset.Earliest,
            // The broker creates topics on first use; without this, subscribing to a topic nobody wrote to yet fails.
            AllowAutoCreateTopics = true,
        }).Build();

        using var deadLetters = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true,
        }).Build();

        consumer.Subscribe(topics);
        LogSubscribed(settings.GroupId, string.Join(", ", topics));

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string> result;
                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException exception)
                {
                    // e.g. the broker is restarting: wait and read again, the position is kept.
                    LogConsumeFailed(exception);
                    await Task.Delay(TimeSpan.FromSeconds(1), timeProvider, stoppingToken);
                    continue;
                }

                await ProcessAsync(result, deadLetters, stoppingToken);
                consumer.Commit(result);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The app is stopping.
        }
        finally
        {
            // Leaves the group cleanly, so its partitions are handed to another instance at once.
            consumer.Close();
        }
    }

    private async Task ProcessAsync(
        ConsumeResult<string, string> result, IProducer<string, string> deadLetters, CancellationToken cancellationToken)
    {
        var typeName = ReadHeader(result.Message.Headers, EventHeaders.EventType);
        var integrationEvent = typeName is null ? null : EventSerializer.Deserialize(typeName, result.Message.Value);
        if (integrationEvent is null)
        {
            await DeadLetterAsync(deadLetters, result, $"Unknown event type '{typeName}' or invalid JSON.", cancellationToken);
            return;
        }

        // A topic may carry event types this service does not care about: those are simply skipped.
        var handlers = _subscriptions.Where(subscription =>
            subscription.Topic == result.Topic && subscription.EventType == integrationEvent.GetType());

        foreach (var subscription in handlers)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await HandleOnceAsync(subscription, integrationEvent, cancellationToken);
                    break;
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    if (attempt == MaxAttempts)
                    {
                        LogGaveUp(exception, integrationEvent.EventId, subscription.Consumer, MaxAttempts);
                        await DeadLetterAsync(deadLetters, result, exception.Message, cancellationToken);
                        break;
                    }

                    // Waiting keeps this partition's order: nothing behind this message is handled meanwhile.
                    LogRetrying(exception, integrationEvent.EventId, subscription.Consumer, attempt);
                    await Task.Delay(TimeSpan.FromSeconds(attempt), timeProvider, cancellationToken);
                }
            }
        }
    }

    private async Task HandleOnceAsync(
        EventSubscription subscription, IntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        // A fresh scope (and DbContext) per attempt, so a failed attempt leaves nothing behind.
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
        var inbox = dbContext.Set<InboxMessage>();

        var alreadyHandled = await inbox.AnyAsync(
            message => message.EventId == integrationEvent.EventId && message.Consumer == subscription.Consumer,
            cancellationToken);
        if (alreadyHandled)
        {
            LogDuplicate(integrationEvent.EventId, subscription.Consumer);
            return;
        }

        inbox.Add(InboxMessage.Create(
            integrationEvent.EventId, subscription.Consumer, EventSerializer.TypeName(integrationEvent), timeProvider.GetUtcNow()));

        await subscription.Handle(scope.ServiceProvider, integrationEvent, cancellationToken);

        // Saves the inbox row when the handler had nothing to save itself; otherwise there is nothing left to save.
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task DeadLetterAsync(
        IProducer<string, string> deadLetters, ConsumeResult<string, string> result, string reason, CancellationToken cancellationToken)
    {
        // The original message, unchanged, plus the reason: it can be inspected and replayed by hand.
        var headers = new Headers();
        foreach (var header in result.Message.Headers)
        {
            headers.Add(header.Key, header.GetValueBytes());
        }

        headers.Add(EventHeaders.DeadLetterReason, Encoding.UTF8.GetBytes(reason.Length > 1000 ? reason[..1000] : reason));

        var topic = Topics.DeadLetter(result.Topic);
        await deadLetters.ProduceAsync(
            topic,
            new Message<string, string> { Key = result.Message.Key, Value = result.Message.Value, Headers = headers },
            cancellationToken);

        LogDeadLettered(result.Topic, result.Partition.Value, result.Offset.Value, topic, reason);
    }

    private static string? ReadHeader(Headers? headers, string name) =>
        headers is not null && headers.TryGetLastBytes(name, out var bytes) ? Encoding.UTF8.GetString(bytes) : null;

    [LoggerMessage(Level = LogLevel.Information, Message = "Consumer group {GroupId} subscribed to {Topics}")]
    private partial void LogSubscribed(string groupId, string topics);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read from Kafka; retrying")]
    private partial void LogConsumeFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Event {EventId} was already handled by {Consumer}; skipped")]
    private partial void LogDuplicate(Guid eventId, string consumer);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Handling event {EventId} in {Consumer} failed (attempt {Attempt}); retrying")]
    private partial void LogRetrying(Exception exception, Guid eventId, string consumer, int attempt);

    [LoggerMessage(Level = LogLevel.Error, Message = "Handling event {EventId} in {Consumer} failed {Attempts} times; dead-lettering it")]
    private partial void LogGaveUp(Exception exception, Guid eventId, string consumer, int attempts);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {Topic}[{Partition}]@{Offset} sent to {DeadLetterTopic}: {Reason}")]
    private partial void LogDeadLettered(string topic, int partition, long offset, string deadLetterTopic, string reason);
}
