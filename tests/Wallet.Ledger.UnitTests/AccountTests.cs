using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;
using static Wallet.Ledger.UnitTests.LedgerTestData;

namespace Wallet.Ledger.UnitTests;

public class AccountTests
{
    [Fact]
    public void Open_CustomerAccount_StartsEmptyAndRaisesAccountOpened()
    {
        var result = Account.Open(AccountType.Customer, "alice", Currency.Eur, Now);

        Assert.True(result.IsSuccess);
        var account = result.Value;
        Assert.Equal(Eur(0), account.Balance);
        Assert.Equal(Eur(0), account.AvailableBalance);
        var opened = Assert.IsType<AccountOpened>(Assert.Single(account.DomainEvents));
        Assert.Equal(account.Id, opened.AccountId);
    }

    [Theory]
    [InlineData(AccountType.Customer)]
    [InlineData(AccountType.Merchant)]
    public void Open_UserAccountWithoutOwner_Fails(AccountType type)
    {
        var result = Account.Open(type, " ", Currency.Eur, Now);

        Assert.Equal(AccountErrors.OwnerRequired, result.Error);
    }

    [Theory]
    [InlineData(AccountType.Clearing)]
    [InlineData(AccountType.Fees)]
    public void Open_SystemAccountWithOwner_Fails(AccountType type)
    {
        var result = Account.Open(type, "alice", Currency.Eur, Now);

        Assert.Equal(AccountErrors.SystemAccountCannotHaveOwner, result.Error);
    }

    [Fact]
    public void PlaceHold_ReducesAvailableButNotLedgerBalance()
    {
        var account = CustomerWithBalance(100m);

        var result = account.PlaceHold(Guid.NewGuid(), Eur(30m), Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(Eur(100m), account.Balance);
        Assert.Equal(Eur(70m), account.AvailableBalance);
        Assert.IsType<FundsReserved>(Assert.Single(account.DomainEvents));
    }

    [Fact]
    public void PlaceHold_ForExactlyTheAvailableBalance_Succeeds()
    {
        var account = CustomerWithBalance(50m);

        var result = account.PlaceHold(Guid.NewGuid(), Eur(50m), Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(Eur(0m), account.AvailableBalance);
    }

    [Fact]
    public void PlaceHold_MoreThanAvailable_FailsWithInsufficientFunds()
    {
        var account = CustomerWithBalance(100m);
        account.PlaceHold(Guid.NewGuid(), Eur(80m), Now);

        var result = account.PlaceHold(Guid.NewGuid(), Eur(20.01m), Now);

        Assert.Equal(AccountErrors.InsufficientFunds, result.Error);
        Assert.Equal(Eur(20m), account.AvailableBalance);
    }

    [Fact]
    public void PlaceHold_SameReferenceTwice_FailsWithHoldAlreadyExists()
    {
        var account = CustomerWithBalance(100m);
        var reference = Guid.NewGuid();
        account.PlaceHold(reference, Eur(10m), Now);

        var result = account.PlaceHold(reference, Eur(10m), Now);

        Assert.Equal(AccountErrors.HoldAlreadyExists, result.Error);
        Assert.Equal(Eur(90m), account.AvailableBalance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void PlaceHold_NonPositiveAmount_Fails(decimal amount)
    {
        var account = CustomerWithBalance(100m);

        var result = account.PlaceHold(Guid.NewGuid(), Eur(amount), Now);

        Assert.Equal(AccountErrors.AmountMustBePositive, result.Error);
    }

    [Fact]
    public void PlaceHold_DifferentCurrency_Fails()
    {
        var account = CustomerWithBalance(100m);

        var result = account.PlaceHold(Guid.NewGuid(), Usd(10m), Now);

        Assert.Equal(AccountErrors.CurrencyMismatch, result.Error);
    }

    [Fact]
    public void ReleaseHold_RestoresAvailableBalance()
    {
        var account = CustomerWithBalance(100m);
        var reference = Guid.NewGuid();
        account.PlaceHold(reference, Eur(40m), Now);
        account.ClearDomainEvents();

        var result = account.ReleaseHold(reference, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(Eur(100m), account.AvailableBalance);
        Assert.Equal(HoldStatus.Released, Assert.Single(account.Holds).Status);
        Assert.IsType<HoldReleased>(Assert.Single(account.DomainEvents));
    }

    [Fact]
    public void ReleaseHold_Twice_FailsWithHoldNotActive()
    {
        var account = CustomerWithBalance(100m);
        var reference = Guid.NewGuid();
        account.PlaceHold(reference, Eur(40m), Now);
        account.ReleaseHold(reference, Now);

        var result = account.ReleaseHold(reference, Now);

        Assert.Equal(AccountErrors.HoldNotActive, result.Error);
    }

    [Fact]
    public void ReleaseHold_UnknownReference_FailsWithHoldNotFound()
    {
        var account = CustomerWithBalance(100m);

        var result = account.ReleaseHold(Guid.NewGuid(), Now);

        Assert.Equal(AccountErrors.HoldNotFound, result.Error);
    }
}
