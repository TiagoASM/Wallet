using Wallet.Fraud.Application.Abstractions;
using Wallet.Fraud.Domain.Decisions;
using Wallet.SharedKernel;

namespace Wallet.Fraud.UnitTests.Application;

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

/// <summary>Behaves like the Redis counters: every write is keyed by transfer id, so repeating one changes nothing.</summary>
internal sealed class InMemoryRiskCounters : IRiskCounters
{
    public Dictionary<(string User, Guid Transfer), DateTimeOffset> Attempts { get; } = [];

    public Dictionary<(string User, string Currency, DateOnly Day, Guid Transfer), decimal> Approved { get; } = [];

    public HashSet<(string User, Guid Destination)> Beneficiaries { get; } = [];

    public Task<int> RecordAttemptAndCountRecentAsync(
        string userId, Guid transferId, DateTimeOffset requestedAt, TimeSpan window, CancellationToken cancellationToken)
    {
        Attempts[(userId, transferId)] = requestedAt;
        var count = Attempts.Count(entry => entry.Key.User == userId && entry.Value > requestedAt - window && entry.Value <= requestedAt);
        return Task.FromResult(count);
    }

    public Task<decimal> GetApprovedOnAsync(string userId, Currency currency, DateOnly day, CancellationToken cancellationToken) =>
        Task.FromResult(Approved
            .Where(entry => entry.Key.User == userId && entry.Key.Currency == currency.Code && entry.Key.Day == day)
            .Sum(entry => entry.Value));

    public Task<bool> IsKnownBeneficiaryAsync(string userId, Guid destinationAccountId, CancellationToken cancellationToken) =>
        Task.FromResult(Beneficiaries.Contains((userId, destinationAccountId)));

    public Task RecordApprovedAsync(
        string userId, Guid transferId, Guid destinationAccountId, Money amount, DateOnly day, CancellationToken cancellationToken)
    {
        Approved[(userId, amount.Currency.Code, day, transferId)] = amount.Amount;
        Beneficiaries.Add((userId, destinationAccountId));
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryFraudDecisionRepository : IFraudDecisionRepository
{
    public List<FraudDecision> Added { get; } = [];

    public Task<FraudDecision?> GetByTransferIdAsync(Guid transferId, CancellationToken cancellationToken) =>
        Task.FromResult(Added.SingleOrDefault(decision => decision.TransferId == transferId));

    public void Add(FraudDecision decision) => Added.Add(decision);
}

internal sealed class InMemoryAccountOwners : IAccountOwners
{
    public Dictionary<Guid, string> Owners { get; } = [];

    public Task<string?> GetOwnerAsync(Guid accountId, CancellationToken cancellationToken) =>
        Task.FromResult(Owners.TryGetValue(accountId, out var owner) ? owner : null);

    public void Add(Guid accountId, string ownerId) => Owners.Add(accountId, ownerId);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}
