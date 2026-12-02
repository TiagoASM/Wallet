using Wallet.Fraud.Application.Accounts.RecordAccountOwner;

namespace Wallet.Fraud.UnitTests.Application;

public class RecordAccountOwnerHandlerTests
{
    private readonly InMemoryAccountOwners _accountOwners = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task NewAccount_IsRememberedWithItsOwner()
    {
        var accountId = Guid.CreateVersion7();

        var result = await Handle(new RecordAccountOwnerCommand(accountId, "alice"));

        Assert.True(result.IsSuccess);
        Assert.Equal("alice", _accountOwners.Owners[accountId]);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task KnownAccount_IsLeftAsItWas()
    {
        var accountId = Guid.CreateVersion7();
        await Handle(new RecordAccountOwnerCommand(accountId, "alice"));

        var again = await Handle(new RecordAccountOwnerCommand(accountId, "alice"));

        Assert.True(again.IsSuccess);
        Assert.Single(_accountOwners.Owners);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    private Task<SharedKernel.Result> Handle(RecordAccountOwnerCommand command) =>
        new RecordAccountOwnerHandler(_accountOwners, _unitOfWork).Handle(command, TestContext.Current.CancellationToken);
}
