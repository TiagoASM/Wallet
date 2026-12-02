using Wallet.Payments.Domain.Transfers;

namespace Wallet.Payments.Application.Transfers.RecordFraudDecision;

/// <summary>Fraud decided on the transfer. Comes from <c>fraud.decided</c>, never from HTTP.</summary>
public sealed record RecordFraudDecisionCommand(Guid TransferId, FraudOutcome Outcome, int Score);
