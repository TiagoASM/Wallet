using Wallet.Contracts;

namespace Wallet.Messaging.Kafka;

/// <summary>
/// Sends one event to Kafka. Only the outbox worker calls it: application code writes events to the outbox,
/// never straight to Kafka, so a crash cannot lose an event or publish one for a change that was rolled back.
/// </summary>
public interface IEventProducer
{
    /// <param name="key">Messages with the same key go to the same partition, so they are read in order.</param>
    Task ProduceAsync(string topic, string key, IntegrationEvent integrationEvent, CancellationToken cancellationToken);
}
