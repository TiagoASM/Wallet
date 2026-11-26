using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Application.Abstractions;

public interface IAccountRepository
{
    void Add(Account account);

    /// <summary>Loads the whole aggregate (including holds) for changing it; null when it does not exist.</summary>
    Task<Account?> GetByIdAsync(AccountId accountId, CancellationToken cancellationToken);

    Task<Account?> GetClearingAccountAsync(Currency currency, CancellationToken cancellationToken);
}
