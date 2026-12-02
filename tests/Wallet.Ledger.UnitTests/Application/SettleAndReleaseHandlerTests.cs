using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Application.Transfers.ReleaseHold;
using Wallet.Ledger.Application.Transfers.SettleTransfer;
using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;
using Wallet.SharedKernel;
using static Wallet.Ledger.UnitTests.LedgerTestData;

namespace Wallet.Ledger.UnitTests.Application;

public class SettleAndReleaseHandlerTests
{
    private readonly InMemoryAccountRepository _accounts = new();
    private readonly InMemoryLedgerTransactionRepository _transactions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly Account _source = CustomerWithBalance(100m, "alice");
    private readonly Account _destination = Customer("bob");
    private readonly Guid _transferId = Guid.CreateVersion7();

    public SettleAndReleaseHandlerTests()
    {
        _source.PlaceHold(_transferId, Eur(30m), Now);
        _source.ClearDomainEvents();
        _destination.ClearDomainEvents();
        _accounts.Stored.Add(_source);
        _accounts.Stored.Add(_destination);
    }

    [Fact]
    public async Task Settle_MovesTheHeldMoneyAndConsumesTheHold()
    {
        var result = await Settle();

        Assert.True(result.IsSuccess);
        Assert.Equal(Eur(70m), _source.Balance);
        Assert.Equal(Eur(70m), _source.AvailableBalance);
        Assert.Equal(Eur(30m), _destination.Balance);
        Assert.Equal(HoldStatus.Consumed, Assert.Single(_source.Holds).Status);
        var transaction = Assert.Single(_transactions.Added);
        Assert.Equal(_transferId, transaction.Reference);
        Assert.IsType<TransferSettled>(Assert.Single(transaction.DomainEvents));
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Settle_Twice_MovesTheMoneyOnce()
    {
        await Settle();

        var again = await Settle();

        Assert.True(again.IsSuccess);
        Assert.Equal(Eur(70m), _source.Balance);
        Assert.Equal(Eur(30m), _destination.Balance);
        Assert.Single(_transactions.Added);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Settle_WithoutAHoldForTheTransfer_Fails()
    {
        var result = await new SettleTransferHandler(_accounts, _transactions, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new SettleTransferCommand(Guid.CreateVersion7(), _source.Id.Value, _destination.Id.Value), TestContext.Current.CancellationToken);

        Assert.Equal(AccountErrors.HoldNotFound, result.Error);
        Assert.Empty(_transactions.Added);
    }

    [Fact]
    public async Task Settle_AReleasedHold_Fails()
    {
        await Release();

        var result = await Settle();

        Assert.Equal(AccountErrors.HoldNotActive, result.Error);
        Assert.Equal(Eur(100m), _source.Balance);
        Assert.Empty(_transactions.Added);
    }

    [Fact]
    public async Task Settle_ConcurrentChange_ReturnsConcurrencyConflict()
    {
        _unitOfWork.FailWithConcurrencyConflict = true;

        var result = await Settle();

        Assert.Equal(LedgerErrors.ConcurrencyConflict, result.Error);
    }

    [Fact]
    public async Task Release_GivesTheMoneyBackAndMovesNothing()
    {
        var result = await Release();

        Assert.True(result.IsSuccess);
        Assert.Equal(Eur(100m), _source.Balance);
        Assert.Equal(Eur(100m), _source.AvailableBalance);
        Assert.Equal(HoldStatus.Released, Assert.Single(_source.Holds).Status);
        Assert.IsType<HoldReleased>(Assert.Single(_source.DomainEvents));
        Assert.Empty(_transactions.Added);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Release_Twice_IsHarmless()
    {
        await Release();

        var again = await Release();

        Assert.True(again.IsSuccess);
        Assert.Single(_source.DomainEvents);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Release_ASettledHold_Fails()
    {
        await Settle();

        var result = await Release();

        Assert.Equal(AccountErrors.HoldNotActive, result.Error);
        Assert.Equal(Eur(70m), _source.Balance);
    }

    private Task<Result> Settle() =>
        new SettleTransferHandler(_accounts, _transactions, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new SettleTransferCommand(_transferId, _source.Id.Value, _destination.Id.Value), TestContext.Current.CancellationToken);

    private Task<Result> Release() =>
        new ReleaseHoldHandler(_accounts, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new ReleaseHoldCommand(_transferId, _source.Id.Value), TestContext.Current.CancellationToken);
}
