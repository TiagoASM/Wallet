using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Application.Accounts;
using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;
using Wallet.SharedKernel;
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
    public List<Account> Stored { get; } = [];

    public List<Account> Added { get; } = [];

    public void Add(Account account) => Added.Add(account);

    public Task<Account?> GetByIdAsync(AccountId accountId, CancellationToken cancellationToken) =>
        Task.FromResult(Stored.SingleOrDefault(account => account.Id == accountId));

    public Task<Account?> GetClearingAccountAsync(Currency currency, CancellationToken cancellationToken) =>
        Task.FromResult(Stored.SingleOrDefault(account => account.Type == AccountType.Clearing && account.Currency == currency));
}

internal sealed class InMemoryLedgerTransactionRepository : ILedgerTransactionRepository
{
    public List<LedgerTransaction> Added { get; } = [];

    public void Add(LedgerTransaction transaction) => Added.Add(transaction);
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

    /// <summary>Simulates another request having changed the account in the meantime.</summary>
    public bool FailWithConcurrencyConflict { get; set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (FailWithConcurrencyConflict)
        {
            throw new ConcurrencyConflictException(new InvalidOperationException("simulated"));
        }

        SaveCount++;
        return Task.FromResult(1);
    }
}
