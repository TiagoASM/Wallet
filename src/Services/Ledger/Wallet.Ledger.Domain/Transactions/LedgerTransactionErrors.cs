using Wallet.SharedKernel;

namespace Wallet.Ledger.Domain.Transactions;

public static class LedgerTransactionErrors
{
    public static readonly Error NotAClearingAccount =
        Error.Validation("LedgerTransaction.NotAClearingAccount", "Deposits must come from the clearing account.");

    public static readonly Error DepositOnlyToCustomers =
        Error.Validation("LedgerTransaction.DepositOnlyToCustomers", "Deposits can only be made into customer accounts.");

    public static readonly Error SameAccount =
        Error.Validation("LedgerTransaction.SameAccount", "Source and destination must be different accounts.");

    public static readonly Error CurrencyMismatch =
        Error.Validation("LedgerTransaction.CurrencyMismatch", "Source and destination accounts use different currencies.");

    public static readonly Error Unbalanced =
        Error.Failure("LedgerTransaction.Unbalanced", "Debits and credits of a ledger transaction must be equal.");
}
