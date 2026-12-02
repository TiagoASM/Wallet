using Microsoft.EntityFrameworkCore;
using Wallet.Fraud.Application.Abstractions;
using Wallet.Fraud.Domain.Decisions;

namespace Wallet.Fraud.Infrastructure.Persistence.Repositories;

internal sealed class FraudDecisionRepository(FraudDbContext context) : IFraudDecisionRepository
{
    public Task<FraudDecision?> GetByTransferIdAsync(Guid transferId, CancellationToken cancellationToken) =>
        context.Decisions.SingleOrDefaultAsync(decision => decision.Id == transferId, cancellationToken);

    public void Add(FraudDecision decision) => context.Decisions.Add(decision);
}
