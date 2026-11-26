using Wallet.Ledger.Domain.Transactions;

namespace Wallet.Ledger.Application.Abstractions;

/// <summary>Ledger transactions are only ever added: postings are immutable.</summary>
public interface ILedgerTransactionRepository
{
    void Add(LedgerTransaction transaction);
}
