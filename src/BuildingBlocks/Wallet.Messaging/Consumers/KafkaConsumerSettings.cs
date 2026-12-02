namespace Wallet.Messaging.Consumers;

/// <param name="GroupId">
/// The consumer group, one per service (e.g. "ledger"). Kafka remembers the group's position in each topic,
/// so after a restart the service continues where it stopped.
/// </param>
internal sealed record KafkaConsumerSettings(string GroupId);
