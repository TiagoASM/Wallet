using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Domain.Transactions;

namespace Wallet.Ledger.Infrastructure.Persistence.Repositories;

internal sealed class LedgerTransactionRepository(LedgerDbContext context) : ILedgerTransactionRepository
{
    public void Add(LedgerTransaction transaction) => context.Transactions.Add(transaction);
}
