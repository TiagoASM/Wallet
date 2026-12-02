namespace Wallet.Contracts.Fraud;

/// <summary>
/// Published by Fraud on <see cref="Topics.FraudDecided"/> once per transfer. Payments settles an Approved transfer,
/// releases a Rejected one and leaves a Review one on hold for an analyst. Message key: <see cref="SourceAccountId"/>.
/// </summary>
public sealed record FraudDecided : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    public required Guid SourceAccountId { get; init; }

    /// <summary>"Approved", "Review" or "Rejected".</summary>
    public required string Outcome { get; init; }

    /// <summary>0 to 100.</summary>
    public required int Score { get; init; }

    /// <summary>Names of the rules that fired, e.g. "HighAmount"; empty when none did.</summary>
    public required IReadOnlyList<string> Reasons { get; init; }
}
