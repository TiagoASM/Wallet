using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;
using static Wallet.Ledger.UnitTests.LedgerTestData;

namespace Wallet.Ledger.UnitTests;

public class LedgerTransactionTests
{
    [Fact]
    public void Deposit_DebitsClearingAndCreditsCustomer()
    {
        var clearing = Clearing();
        var customer = Customer();

        var result = LedgerTransaction.Deposit(clearing, customer, Eur(250m), Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(Eur(250m), customer.Balance);
        Assert.Equal(Eur(-250m), clearing.Balance);
        AssertBalanced(result.Value);
        var deposited = Assert.IsType<FundsDeposited>(Assert.Single(result.Value.DomainEvents));
        Assert.Equal(customer.Id, deposited.AccountId);
        Assert.Equal(customer.OwnerId, deposited.OwnerId);
        Assert.Equal(Eur(250m), deposited.Amount);
        Assert.Equal(Now, deposited.OccurredAt);
    }

    [Fact]
    public void Deposit_FromAnAccountThatIsNotClearing_Fails()
    {
        var result = LedgerTransaction.Deposit(Customer("bob"), Customer(), Eur(10m), Now);

        Assert.Equal(LedgerTransactionErrors.NotAClearingAccount, result.Error);
    }

    [Fact]
    public void Deposit_IntoAMerchantAccount_Fails()
    {
        var merchant = Account.Open(AccountType.Merchant, "shop", SharedKernel.Currency.Eur, Now).Value;

        var result = LedgerTransaction.Deposit(Clearing(), merchant, Eur(10m), Now);

        Assert.Equal(LedgerTransactionErrors.DepositOnlyToCustomers, result.Error);
    }

    [Fact]
    public void Deposit_NonPositiveAmount_FailsAndChangesNothing()
    {
        var clearing = Clearing();
        var customer = Customer();

        var result = LedgerTransaction.Deposit(clearing, customer, Eur(0m), Now);

        Assert.Equal(AccountErrors.AmountMustBePositive, result.Error);
        Assert.Equal(Eur(0m), customer.Balance);
        Assert.Equal(Eur(0m), clearing.Balance);
    }

    [Fact]
    public void Settle_MovesHeldMoneyAndConsumesTheHold()
    {
        var source = CustomerWithBalance(100m, "alice");
        var destination = Customer("bob");
        var reference = Guid.NewGuid();
        source.PlaceHold(reference, Eur(30m), Now);

        var result = LedgerTransaction.Settle(source, destination, reference, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(Eur(70m), source.Balance);
        Assert.Equal(Eur(70m), source.AvailableBalance);
        Assert.Equal(Eur(30m), destination.Balance);
        Assert.Equal(HoldStatus.Consumed, Assert.Single(source.Holds).Status);
        Assert.Equal(reference, result.Value.Reference);
        AssertBalanced(result.Value);
        Assert.IsType<TransferSettled>(Assert.Single(result.Value.DomainEvents));
    }

    [Fact]
    public void Settle_KeepsOtherHoldsInPlace()
    {
        var source = CustomerWithBalance(100m, "alice");
        var settled = Guid.NewGuid();
        source.PlaceHold(settled, Eur(30m), Now);
        source.PlaceHold(Guid.NewGuid(), Eur(50m), Now);

        LedgerTransaction.Settle(source, Customer("bob"), settled, Now);

        Assert.Equal(Eur(70m), source.Balance);
        Assert.Equal(Eur(20m), source.AvailableBalance);
    }

    [Fact]
    public void Settle_WithoutAHold_FailsAndMovesNothing()
    {
        var source = CustomerWithBalance(100m, "alice");
        var destination = Customer("bob");

        var result = LedgerTransaction.Settle(source, destination, Guid.NewGuid(), Now);

        Assert.Equal(AccountErrors.HoldNotFound, result.Error);
        Assert.Equal(Eur(100m), source.Balance);
        Assert.Equal(Eur(0m), destination.Balance);
    }

    [Fact]
    public void Settle_AReleasedHold_Fails()
    {
        var source = CustomerWithBalance(100m, "alice");
        var reference = Guid.NewGuid();
        source.PlaceHold(reference, Eur(30m), Now);
        source.ReleaseHold(reference, Now);

        var result = LedgerTransaction.Settle(source, Customer("bob"), reference, Now);

        Assert.Equal(AccountErrors.HoldNotActive, result.Error);
    }

    [Fact]
    public void Settle_IntoTheSameAccount_Fails()
    {
        var account = CustomerWithBalance(100m);
        var reference = Guid.NewGuid();
        account.PlaceHold(reference, Eur(30m), Now);

        var result = LedgerTransaction.Settle(account, account, reference, Now);

        Assert.Equal(LedgerTransactionErrors.SameAccount, result.Error);
        Assert.Equal(Eur(70m), account.AvailableBalance);
    }

    [Fact]
    public void LedgerAsAWhole_StaysBalancedAcrossOperations()
    {
        var clearing = Clearing();
        var alice = Customer("alice");
        var bob = Customer("bob");
        var reference = Guid.NewGuid();

        LedgerTransaction.Deposit(clearing, alice, Eur(500m), Now);
        alice.PlaceHold(reference, Eur(120.5m), Now);
        LedgerTransaction.Settle(alice, bob, reference, Now);

        var total = clearing.Balance.Amount + alice.Balance.Amount + bob.Balance.Amount;
        Assert.Equal(0m, total);
        Assert.Equal(Eur(379.5m), alice.Balance);
        Assert.Equal(Eur(120.5m), bob.Balance);
    }

    private static void AssertBalanced(LedgerTransaction transaction)
    {
        var debits = transaction.Postings.Where(p => p.Direction == PostingDirection.Debit).Sum(p => p.Amount.Amount);
        var credits = transaction.Postings.Where(p => p.Direction == PostingDirection.Credit).Sum(p => p.Amount.Amount);
        Assert.Equal(debits, credits);
        Assert.All(transaction.Postings, posting => Assert.True(posting.Amount.IsPositive));
    }
}
