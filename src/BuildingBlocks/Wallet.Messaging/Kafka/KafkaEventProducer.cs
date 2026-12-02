using System.Text;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using Wallet.Contracts;

namespace Wallet.Messaging.Kafka;

internal sealed class KafkaEventProducer : IEventProducer, IDisposable
{
    private readonly IProducer<string, string> _producer;

    public KafkaEventProducer(IOptions<KafkaOptions> options)
    {
        var config = new ProducerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            // The broker confirms only after every in-sync replica has the message.
            Acks = Acks.All,
            // Internal retries cannot write the same message twice or change the order within a partition.
            EnableIdempotence = true,
            // Give up after 30 s (default is 5 min) so the outbox worker records the failure and retries.
            MessageTimeoutMs = 30_000,
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task ProduceAsync(
        string topic, string key, IntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var message = new Message<string, string>
        {
            Key = key,
            Value = EventSerializer.Serialize(integrationEvent),
            Headers = new Headers
            {
                { EventHeaders.EventType, Encoding.UTF8.GetBytes(EventSerializer.TypeName(integrationEvent)) },
                { EventHeaders.EventId, Encoding.UTF8.GetBytes(integrationEvent.EventId.ToString()) },
                { EventHeaders.CorrelationId, Encoding.UTF8.GetBytes(integrationEvent.CorrelationId.ToString()) },
            },
        };

        // Completes when the broker has stored the message; throws ProduceException if it could not.
        await _producer.ProduceAsync(topic, message, cancellationToken);
    }

    public void Dispose()
    {
        // Sends anything still buffered before the app shuts down.
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
