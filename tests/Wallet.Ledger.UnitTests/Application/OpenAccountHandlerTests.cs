using Wallet.Ledger.Application.Accounts.OpenAccount;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;
using static Wallet.Ledger.UnitTests.LedgerTestData;

namespace Wallet.Ledger.UnitTests.Application;

public class OpenAccountHandlerTests
{
    private readonly InMemoryAccountRepository _accounts = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Handle_OpensAndSavesACustomerAccountForTheCurrentUser()
    {
        var handler = CreateHandler("alice");

        var result = await handler.Handle(new OpenAccountCommand(Currency: null), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var account = Assert.Single(_accounts.Added);
        Assert.Equal(result.Value, account.Id.Value);
        Assert.Equal("alice", account.OwnerId);
        Assert.Equal(AccountType.Customer, account.Type);
        Assert.Equal(Currency.Eur, account.Currency);
        Assert.Equal(Now, account.OpenedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_WithACurrency_UsesIt()
    {
        var result = await CreateHandler("alice").Handle(new OpenAccountCommand("usd"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("USD", Assert.Single(_accounts.Added).Currency.Code);
    }

    [Fact]
    public async Task Handle_WithAnInvalidCurrency_FailsAndSavesNothing()
    {
        var result = await CreateHandler("alice").Handle(new OpenAccountCommand("EURO"), TestContext.Current.CancellationToken);

        Assert.Equal(MoneyErrors.InvalidCurrency, result.Error);
        Assert.Empty(_accounts.Added);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    private OpenAccountHandler CreateHandler(string userId) =>
        new(new FakeCurrentUser(userId), _accounts, _unitOfWork, new FixedTimeProvider(Now));
}
