using Wallet.Payments.Application.Transfers.CompleteTransfer;
using Wallet.Payments.Application.Transfers.FailTransfer;
using Wallet.Payments.Application.Transfers.MarkFundsReserved;
using Wallet.Payments.Application.Transfers.RecordFraudDecision;
using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;

namespace Wallet.Payments.UnitTests.Application;

/// <summary>The use cases behind Ledger's two answers to a transfer: funds reserved, or reservation failed.</summary>
public class LedgerAnswerHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private readonly InMemoryTransferRepository _transfers = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly Transfer _transfer = Transfer.Request(
        "alice", Guid.CreateVersion7(), Guid.CreateVersion7(), Money.Create(25m, Currency.Eur).Value, Now).Value;

    public LedgerAnswerHandlerTests() => _transfers.Add(_transfer);

    [Fact]
    public async Task MarkFundsReserved_MovesTheTransferAndSaves()
    {
        var result = await new MarkFundsReservedHandler(_transfers, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new MarkFundsReservedCommand(_transfer.Id.Value), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransferStatus.FundsReserved, _transfer.Status);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task MarkFundsReserved_UnknownTransfer_FailsAndSavesNothing()
    {
        var result = await new MarkFundsReservedHandler(_transfers, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new MarkFundsReservedCommand(Guid.CreateVersion7()), TestContext.Current.CancellationToken);

        Assert.Equal(TransferErrors.NotFound, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task FailTransfer_MovesTheTransferWithTheReasonAndSaves()
    {
        var result = await new FailTransferHandler(_transfers, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(
                new FailTransferCommand(_transfer.Id.Value, "Account.InsufficientFunds", "Not enough money."),
                TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransferStatus.Failed, _transfer.Status);
        Assert.Equal("Account.InsufficientFunds", _transfer.FailureReason);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RecordFraudDecision_StoresTheVerdictAndSaves()
    {
        _transfer.MarkFundsReserved(Now);

        var result = await new RecordFraudDecisionHandler(_transfers, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new RecordFraudDecisionCommand(_transfer.Id.Value, FraudOutcome.Approved, 0), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransferStatus.FraudApproved, _transfer.Status);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RecordFraudDecision_UnknownTransfer_FailsAndSavesNothing()
    {
        var result = await new RecordFraudDecisionHandler(_transfers, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new RecordFraudDecisionCommand(Guid.CreateVersion7(), FraudOutcome.Approved, 0), TestContext.Current.CancellationToken);

        Assert.Equal(TransferErrors.NotFound, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(FraudOutcome.Approved, TransferCompletion.Settled, TransferStatus.Settled)]
    [InlineData(FraudOutcome.Rejected, TransferCompletion.Released, TransferStatus.Released)]
    public async Task CompleteTransfer_MovesToTheFinalStateAndSaves(
        FraudOutcome outcome, TransferCompletion completion, TransferStatus expected)
    {
        _transfer.MarkFundsReserved(Now);
        _transfer.RecordFraudDecision(outcome, 0, Now);

        var result = await new CompleteTransferHandler(_transfers, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new CompleteTransferCommand(_transfer.Id.Value, completion), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, _transfer.Status);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CompleteTransfer_StillPending_FailsAndSavesNothing()
    {
        var result = await new CompleteTransferHandler(_transfers, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(new CompleteTransferCommand(_transfer.Id.Value, TransferCompletion.Settled), TestContext.Current.CancellationToken);

        Assert.Equal(TransferErrors.InvalidStatusTransition, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task FailTransfer_AfterFundsWereReserved_FailsAndSavesNothing()
    {
        _transfer.MarkFundsReserved(Now);

        var result = await new FailTransferHandler(_transfers, _unitOfWork, new FixedTimeProvider(Now))
            .Handle(
                new FailTransferCommand(_transfer.Id.Value, "Account.InsufficientFunds", "Not enough money."),
                TestContext.Current.CancellationToken);

        Assert.Equal(TransferErrors.InvalidStatusTransition, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
