using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Domain.Accounts;

namespace Wallet.Ledger.Infrastructure.Persistence.Repositories;

internal sealed class AccountRepository(LedgerDbContext context) : IAccountRepository
{
    public void Add(Account account) => context.Accounts.Add(account);
}
