using Wallet.Fraud.Domain.Decisions;

namespace Wallet.Fraud.Application.Abstractions;

public interface IFraudDecisionRepository
{
    Task<FraudDecision?> GetByTransferIdAsync(Guid transferId, CancellationToken cancellationToken);

    void Add(FraudDecision decision);
}
