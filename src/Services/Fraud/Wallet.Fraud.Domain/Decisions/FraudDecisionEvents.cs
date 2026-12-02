using Wallet.SharedKernel;

namespace Wallet.Fraud.Domain.Decisions;

public sealed record FraudDecided(
    Guid TransferId,
    FraudOutcome Outcome,
    int Score,
    IReadOnlyList<string> Reasons,
    DateTimeOffset OccurredAt) : IDomainEvent;
