using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;
using Wallet.SharedKernel;

namespace Wallet.Ledger.UnitTests;

internal static class LedgerTestData
{
    public static readonly DateTimeOffset Now = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    public static Money Eur(decimal amount) => Money.Create(amount, Currency.Eur).Value;

    public static Money Usd(decimal amount) => Money.Create(amount, Currency.Create("USD").Value).Value;

    public static Account Clearing() => Account.Open(AccountType.Clearing, ownerId: null, Currency.Eur, Now).Value;

    public static Account Customer(string ownerId = "alice") =>
        Account.Open(AccountType.Customer, ownerId, Currency.Eur, Now).Value;

    public static Account CustomerWithBalance(decimal balance, string ownerId = "alice")
    {
        var customer = Customer(ownerId);
        LedgerTransaction.Deposit(Clearing(), customer, Eur(balance), Now);
        customer.ClearDomainEvents();
        return customer;
    }
}
