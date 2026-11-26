namespace Wallet.Ledger.Domain.Transactions;

public readonly record struct LedgerTransactionId(Guid Value)
{
    public static LedgerTransactionId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
