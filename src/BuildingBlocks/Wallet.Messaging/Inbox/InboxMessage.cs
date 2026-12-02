namespace Wallet.Messaging.Inbox;

/// <summary>
/// Proof that a consumer already handled an event. Saved in the same database transaction as the handler's
/// changes, so a redelivered event (Kafka delivers at least once) is recognised and skipped.
/// </summary>
public sealed class InboxMessage
{
    private InboxMessage(Guid eventId, string consumer, string eventType, DateTimeOffset processedAt)
    {
        EventId = eventId;
        Consumer = consumer;
        EventType = eventType;
        ProcessedAt = processedAt;
    }

    public Guid EventId { get; private init; }

    /// <summary>The handler that processed the event: one event may be handled by several handlers of a service.</summary>
    public string Consumer { get; private init; }

    public string EventType { get; private init; }

    public DateTimeOffset ProcessedAt { get; private init; }

    public static InboxMessage Create(Guid eventId, string consumer, string eventType, DateTimeOffset processedAt) =>
        new(eventId, consumer, eventType, processedAt);
}
