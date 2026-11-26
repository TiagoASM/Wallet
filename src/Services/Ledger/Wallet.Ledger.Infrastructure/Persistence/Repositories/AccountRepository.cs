using Microsoft.EntityFrameworkCore;
using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Infrastructure.Persistence.Repositories;

internal sealed class AccountRepository(LedgerDbContext context) : IAccountRepository
{
    public void Add(Account account) => context.Accounts.Add(account);

    public Task<Account?> GetByIdAsync(AccountId accountId, CancellationToken cancellationToken) =>
        context.Accounts
            .Include(account => account.Holds)
            .SingleOrDefaultAsync(account => account.Id == accountId, cancellationToken);

    public Task<Account?> GetClearingAccountAsync(Currency currency, CancellationToken cancellationToken) =>
        context.Accounts
            .Include(account => account.Holds)
            .SingleOrDefaultAsync(account => account.Type == AccountType.Clearing && account.Currency == currency, cancellationToken);
}
