using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Application.Transfers.ReserveFunds;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;
using static Wallet.Ledger.UnitTests.LedgerTestData;

namespace Wallet.Ledger.UnitTests.Application;

public class ReserveFundsHandlerTests
{
    private readonly InMemoryAccountRepository _accounts = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly Account _source = CustomerWithBalance(100m, "alice");
    private readonly Account _destination = Customer("bob");

    public ReserveFundsHandlerTests()
    {
        _accounts.Stored.Add(_source);
        _accounts.Stored.Add(_destination);
    }

    [Fact]
    public async Task Handle_PlacesAHoldForTheTransferAndSaves()
    {
        var command = Command(amount: 30m);

        var result = await Handle(command);

        Assert.True(result.IsSuccess);
        var hold = Assert.Single(_source.Holds);
        Assert.Equal(command.TransferId, hold.Reference);
        Assert.Equal(Eur(30m), hold.Amount);
        Assert.Equal(Eur(70m), _source.AvailableBalance);
        Assert.Equal(Eur(100m), _source.Balance);
        var reserved = Assert.IsType<FundsReserved>(Assert.Single(_source.DomainEvents));
        Assert.Equal(command.TransferId, reserved.Reference);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_SameTransferTwice_PlacesOnlyOneHold()
    {
        var command = Command(amount: 30m);
        await Handle(command);

        var result = await Handle(command);

        Assert.True(result.IsSuccess);
        Assert.Single(_source.Holds);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_SourceOfAnotherUser_FailsAsNotFound()
    {
        var result = await Handle(Command(requestedBy: "mallory"));

        AssertRefused(result, ReservationErrors.SourceAccountNotFound);
    }

    [Fact]
    public async Task Handle_UnknownSource_FailsAsNotFound()
    {
        var result = await Handle(Command(sourceAccountId: Guid.CreateVersion7()));

        AssertRefused(result, ReservationErrors.SourceAccountNotFound);
    }

    [Fact]
    public async Task Handle_UnknownDestination_Fails()
    {
        var result = await Handle(Command(destinationAccountId: Guid.CreateVersion7()));

        AssertRefused(result, ReservationErrors.DestinationAccountNotFound);
    }

    [Fact]
    public async Task Handle_ClearingAccountAsDestination_Fails()
    {
        var clearing = Clearing();
        _accounts.Stored.Add(clearing);

        var result = await Handle(Command(destinationAccountId: clearing.Id.Value));

        AssertRefused(result, ReservationErrors.DestinationAccountNotFound);
    }

    [Fact]
    public async Task Handle_DifferentCurrency_Fails()
    {
        var result = await Handle(Command(currency: "USD"));

        AssertRefused(result, ReservationErrors.CurrencyMismatch);
    }

    [Fact]
    public async Task Handle_MoreThanTheAvailableBalance_FailsWithInsufficientFunds()
    {
        var result = await Handle(Command(amount: 100.01m));

        AssertRefused(result, AccountErrors.InsufficientFunds);
    }

    [Fact]
    public async Task Handle_ConcurrentChange_ReturnsConcurrencyConflict()
    {
        _unitOfWork.FailWithConcurrencyConflict = true;

        var result = await Handle(Command(amount: 30m));

        Assert.Equal(LedgerErrors.ConcurrencyConflict, result.Error);
    }

    private void AssertRefused(Result result, Error expected)
    {
        Assert.Equal(expected, result.Error);
        Assert.Empty(_source.Holds);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    private ReserveFundsCommand Command(
        decimal amount = 10m,
        string requestedBy = "alice",
        Guid? sourceAccountId = null,
        Guid? destinationAccountId = null,
        string currency = "EUR") =>
        new(
            Guid.CreateVersion7(),
            requestedBy,
            sourceAccountId ?? _source.Id.Value,
            destinationAccountId ?? _destination.Id.Value,
            amount,
            currency);

    private Task<Result> Handle(ReserveFundsCommand command) =>
        new ReserveFundsHandler(_accounts, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(command, TestContext.Current.CancellationToken);
}
