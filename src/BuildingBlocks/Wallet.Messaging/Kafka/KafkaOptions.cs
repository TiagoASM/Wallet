namespace Wallet.Messaging.Kafka;

public sealed class KafkaOptions
{
    /// <summary>Kafka broker addresses ("host:port"), from the Aspire connection string <c>kafka</c>.</summary>
    public string BootstrapServers { get; set; } = string.Empty;
}
