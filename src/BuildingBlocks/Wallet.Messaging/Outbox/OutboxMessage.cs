using Wallet.Contracts;

namespace Wallet.Messaging.Outbox;

/// <summary>
/// An event waiting to be published. It is saved in the same database transaction as the change that caused it,
/// so the change and its event are either both stored or both lost.
/// </summary>
public sealed class OutboxMessage
{
    private OutboxMessage(Guid id, string type, string topic, string key, string payload, DateTimeOffset occurredAt)
    {
        Id = id;
        Type = type;
        Topic = topic;
        Key = key;
        Payload = payload;
        OccurredAt = occurredAt;
    }

    /// <summary>Same value as the event's <c>EventId</c>.</summary>
    public Guid Id { get; private init; }

    public string Type { get; private init; }

    public string Topic { get; private init; }

    public string Key { get; private init; }

    /// <summary>The event as JSON, exactly as it will be sent to Kafka.</summary>
    public string Payload { get; private init; }

    public DateTimeOffset OccurredAt { get; private init; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    public int Attempts { get; private set; }

    public string? LastError { get; private set; }

    public static OutboxMessage From(string topic, string key, IntegrationEvent integrationEvent) =>
        new(
            integrationEvent.EventId,
            EventSerializer.TypeName(integrationEvent),
            topic,
            key,
            EventSerializer.Serialize(integrationEvent),
            integrationEvent.OccurredAt);

    internal void MarkProcessed(DateTimeOffset now) => ProcessedAt = now;

    internal void MarkFailed(string error)
    {
        Attempts++;
        LastError = error.Length > 2000 ? error[..2000] : error;
    }
}
