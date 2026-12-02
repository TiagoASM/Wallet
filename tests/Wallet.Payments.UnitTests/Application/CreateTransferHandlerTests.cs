using Wallet.Payments.Application.Transfers.CreateTransfer;
using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;

namespace Wallet.Payments.UnitTests.Application;

public class CreateTransferHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Source = Guid.CreateVersion7();
    private static readonly Guid Destination = Guid.CreateVersion7();

    private readonly InMemoryTransferRepository _transfers = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Handle_StoresAPendingTransferForTheCurrentUser()
    {
        var result = await CreateHandler("alice").Handle(
            new CreateTransferCommand(Source, Destination, 25m, Currency: null), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var transfer = Assert.Single(_transfers.Added);
        Assert.Equal(result.Value, transfer.Id.Value);
        Assert.Equal("alice", transfer.RequestedBy);
        Assert.Equal(TransferStatus.Pending, transfer.Status);
        Assert.Equal(Money.Create(25m, Currency.Eur).Value, transfer.Amount);
        Assert.Equal(Now, transfer.CreatedAt);
        Assert.IsType<TransferRequested>(Assert.Single(transfer.DomainEvents));
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_WithAnInvalidCurrency_FailsAndSavesNothing()
    {
        var result = await CreateHandler("alice").Handle(
            new CreateTransferCommand(Source, Destination, 25m, "EURO"), TestContext.Current.CancellationToken);

        Assert.Equal(MoneyErrors.InvalidCurrency, result.Error);
        AssertNothingSaved();
    }

    [Fact]
    public async Task Handle_WithTooManyDecimals_FailsAndSavesNothing()
    {
        var result = await CreateHandler("alice").Handle(
            new CreateTransferCommand(Source, Destination, 1.00001m, Currency: null), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        AssertNothingSaved();
    }

    [Fact]
    public async Task Handle_ToTheSameAccount_FailsAndSavesNothing()
    {
        var result = await CreateHandler("alice").Handle(
            new CreateTransferCommand(Source, Source, 25m, Currency: null), TestContext.Current.CancellationToken);

        Assert.Equal(TransferErrors.SameAccount, result.Error);
        AssertNothingSaved();
    }

    private void AssertNothingSaved()
    {
        Assert.Empty(_transfers.Added);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    private CreateTransferHandler CreateHandler(string userId) =>
        new(new FakeCurrentUser(userId), _transfers, _unitOfWork, new FixedTimeProvider(Now));
}
