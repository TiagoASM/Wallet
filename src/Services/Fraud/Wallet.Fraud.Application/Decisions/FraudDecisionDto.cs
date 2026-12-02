namespace Wallet.Fraud.Application.Decisions;

public sealed record FraudDecisionDto(Guid TransferId, string Outcome, int Score, IReadOnlyList<string> Reasons);
