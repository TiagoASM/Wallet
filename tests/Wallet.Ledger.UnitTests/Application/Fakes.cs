using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Application.Accounts;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel.Identity;

namespace Wallet.Ledger.UnitTests.Application;

internal sealed class FakeCurrentUser(string userId) : ICurrentUser
{
    public string UserId { get; } = userId;
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class InMemoryAccountRepository : IAccountRepository
{
    public List<Account> Added { get; } = [];

    public void Add(Account account) => Added.Add(account);
}

internal sealed class FakeAccountQueries : IAccountQueries
{
    public List<(string OwnerId, AccountDto Account)> Rows { get; } = [];

    public Task<IReadOnlyList<AccountDto>> GetByOwnerAsync(string ownerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AccountDto>>(Rows.Where(row => row.OwnerId == ownerId).Select(row => row.Account).ToList());

    public Task<AccountDto?> GetByIdForOwnerAsync(Guid accountId, string ownerId, CancellationToken cancellationToken) =>
        Task.FromResult(Rows.Where(row => row.OwnerId == ownerId && row.Account.Id == accountId).Select(row => row.Account).SingleOrDefault());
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
