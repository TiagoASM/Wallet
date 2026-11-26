using Wallet.Ledger.Application.Accounts;
using Wallet.Ledger.Application.Accounts.GetAccount;
using Wallet.Ledger.Application.Accounts.GetMyAccounts;
using Wallet.Ledger.Domain.Accounts;
using static Wallet.Ledger.UnitTests.LedgerTestData;

namespace Wallet.Ledger.UnitTests.Application;

public class AccountQueryHandlerTests
{
    private static readonly AccountDto AliceAccount = new(Guid.NewGuid(), "Customer", "EUR", 100m, 30m, 70m, Now);
    private static readonly AccountDto BobAccount = new(Guid.NewGuid(), "Customer", "EUR", 50m, 0m, 50m, Now);

    private readonly FakeAccountQueries _queries = new()
    {
        Rows = { ("alice", AliceAccount), ("bob", BobAccount) },
    };

    [Fact]
    public async Task GetMyAccounts_ReturnsOnlyTheCurrentUsersAccounts()
    {
        var handler = new GetMyAccountsHandler(new FakeCurrentUser("alice"), _queries);

        var result = await handler.Handle(new GetMyAccountsQuery(), TestContext.Current.CancellationToken);

        Assert.Equal([AliceAccount], result.Value);
    }

    [Fact]
    public async Task GetAccount_OwnAccount_ReturnsIt()
    {
        var handler = new GetAccountHandler(new FakeCurrentUser("alice"), _queries);

        var result = await handler.Handle(new GetAccountQuery(AliceAccount.Id), TestContext.Current.CancellationToken);

        Assert.Equal(AliceAccount, result.Value);
    }

    [Fact]
    public async Task GetAccount_SomeoneElsesAccount_IsNotFound()
    {
        var handler = new GetAccountHandler(new FakeCurrentUser("alice"), _queries);

        var result = await handler.Handle(new GetAccountQuery(BobAccount.Id), TestContext.Current.CancellationToken);

        Assert.Equal(AccountErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task GetAccount_UnknownId_IsNotFound()
    {
        var handler = new GetAccountHandler(new FakeCurrentUser("alice"), _queries);

        var result = await handler.Handle(new GetAccountQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

        Assert.Equal(AccountErrors.NotFound, result.Error);
    }
}
