using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Application.Accounts.Deposit;
using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;
using Wallet.SharedKernel;
using static Wallet.Ledger.UnitTests.LedgerTestData;

namespace Wallet.Ledger.UnitTests.Application;

public class DepositHandlerTests
{
    private readonly InMemoryAccountRepository _accounts = new();
    private readonly InMemoryLedgerTransactionRepository _transactions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly Account _clearing = Clearing();
    private readonly Account _alice = Customer("alice");

    public DepositHandlerTests()
    {
        _accounts.Stored.AddRange([_clearing, _alice]);
    }

    [Fact]
    public async Task Handle_MovesMoneyFromClearingAndSavesOneTransaction()
    {
        var result = await Deposit(_alice.Id, 250m);

        Assert.True(result.IsSuccess);
        Assert.Equal(250m, result.Value.Balance);
        Assert.Equal(250m, result.Value.AvailableBalance);
        Assert.Equal(Eur(-250m), _clearing.Balance);
        var transaction = Assert.Single(_transactions.Added);
        Assert.Equal(LedgerTransactionType.Deposit, transaction.Type);
        Assert.Equal(transaction.Id.Value, result.Value.TransactionId);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_SomeoneElsesAccount_IsNotFoundAndChangesNothing()
    {
        var result = await Deposit(_alice.Id, 250m, userId: "mallory");

        Assert.Equal(AccountErrors.NotFound, result.Error);
        Assert.Equal(Eur(0m), _alice.Balance);
        Assert.Empty(_transactions.Added);
    }

    [Fact]
    public async Task Handle_UnknownAccount_IsNotFound()
    {
        var result = await Deposit(AccountId.New(), 250m);

        Assert.Equal(AccountErrors.NotFound, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task Handle_NonPositiveAmount_FailsAndSavesNothing(decimal amount)
    {
        var result = await Deposit(_alice.Id, amount);

        Assert.Equal(AccountErrors.AmountMustBePositive, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_TooManyDecimalPlaces_Fails()
    {
        var result = await Deposit(_alice.Id, 1.23456m);

        Assert.Equal(MoneyErrors.TooManyDecimalPlaces, result.Error);
    }

    [Fact]
    public async Task Handle_CurrencyWithoutClearingAccount_Fails()
    {
        var dollars = Account.Open(AccountType.Customer, "alice", Currency.Create("USD").Value, Now).Value;
        _accounts.Stored.Add(dollars);

        var result = await Deposit(dollars.Id, 10m);

        Assert.Equal(LedgerErrors.DepositCurrencyNotSupported, result.Error);
    }

    [Fact]
    public async Task Handle_ConcurrencyConflict_ReturnsConflictForRetry()
    {
        _unitOfWork.FailWithConcurrencyConflict = true;

        var result = await Deposit(_alice.Id, 250m);

        Assert.Equal(LedgerErrors.ConcurrencyConflict, result.Error);
    }

    private Task<Result<DepositResult>> Deposit(AccountId accountId, decimal amount, string userId = "alice") =>
        new DepositHandler(new FakeCurrentUser(userId), _accounts, _transactions, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new DepositCommand(accountId.Value, amount), TestContext.Current.CancellationToken);
}
