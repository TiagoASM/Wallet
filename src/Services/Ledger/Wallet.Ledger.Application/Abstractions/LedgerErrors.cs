using Wallet.SharedKernel;

namespace Wallet.Ledger.Application.Abstractions;

public static class LedgerErrors
{
    public static readonly Error ConcurrencyConflict =
        Error.Conflict("Ledger.ConcurrencyConflict", "The account was changed by another operation at the same time. Try again.");

    public static readonly Error DepositCurrencyNotSupported =
        Error.Validation("Ledger.DepositCurrencyNotSupported", "Deposits are not available in this account's currency.");
}
