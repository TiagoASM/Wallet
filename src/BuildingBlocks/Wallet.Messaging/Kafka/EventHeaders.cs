namespace Wallet.Messaging.Kafka;

/// <summary>Kafka header names. Headers let a consumer route or skip a message without parsing its JSON.</summary>
public static class EventHeaders
{
    public const string EventType = "event-type";
    public const string EventId = "event-id";
    public const string CorrelationId = "correlation-id";

    /// <summary>Added to dead-lettered messages: why the consumer gave up on them.</summary>
    public const string DeadLetterReason = "dlq-reason";
}
