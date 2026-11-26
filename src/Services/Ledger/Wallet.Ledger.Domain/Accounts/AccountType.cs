namespace Wallet.Ledger.Domain.Accounts;

public enum AccountType
{
    Customer,
    Merchant,

    /// <summary>Internal account that deposited money comes from. Its balance goes negative by design.</summary>
    Clearing,

    /// <summary>Internal account that collects merchant payment fees.</summary>
    Fees,
}
