using Wallet.Ledger.Domain.Accounts;

namespace Wallet.Ledger.Application.Abstractions;

public interface IAccountRepository
{
    void Add(Account account);
}
