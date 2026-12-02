namespace Wallet.Contracts;

/// <summary>
/// Envelope shared by every event published to Kafka. Contracts use only primitive types
/// (Guid, decimal, string) so services never share domain types.
/// </summary>
public abstract record IntegrationEvent
{
    /// <summary>Unique per message; consumers record it in their inbox to ignore redeliveries.</summary>
    public Guid EventId { get; init; } = Guid.CreateVersion7();

    public required DateTimeOffset OccurredAt { get; init; }

    /// <summary>Links every event of one business flow (e.g. all steps of one transfer).</summary>
    public required Guid CorrelationId { get; init; }
}
