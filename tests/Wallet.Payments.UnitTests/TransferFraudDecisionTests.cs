using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;

namespace Wallet.Payments.UnitTests;

/// <summary>Ledger's hold and Fraud's verdict arrive in parallel, in either order; the result must be the same.</summary>
public class TransferFraudDecisionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private static Transfer NewTransfer()
    {
        var transfer = Transfer.Request(
            "alice", Guid.CreateVersion7(), Guid.CreateVersion7(), Money.Create(25m, Currency.Eur).Value, Now).Value;
        transfer.ClearDomainEvents();
        return transfer;
    }

    [Fact]
    public void HoldThenApproved_RequestsSettlement()
    {
        var transfer = NewTransfer();
        transfer.MarkFundsReserved(Now);

        var result = transfer.RecordFraudDecision(FraudOutcome.Approved, 0, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransferStatus.FraudApproved, transfer.Status);
        var settle = Assert.IsType<SettlementRequested>(Assert.Single(transfer.DomainEvents));
        Assert.Equal(transfer.Id, settle.TransferId);
        Assert.Equal(transfer.DestinationAccountId, settle.DestinationAccountId);
        Assert.Equal(transfer.Amount, settle.Amount);
    }

    [Fact]
    public void ApprovedThenHold_RequestsSettlementWhenTheHoldArrives()
    {
        var transfer = NewTransfer();
        transfer.RecordFraudDecision(FraudOutcome.Approved, 0, Now);

        Assert.Equal(TransferStatus.Pending, transfer.Status);
        Assert.Empty(transfer.DomainEvents);

        transfer.MarkFundsReserved(Now);

        Assert.Equal(TransferStatus.FraudApproved, transfer.Status);
        Assert.IsType<SettlementRequested>(Assert.Single(transfer.DomainEvents));
    }

    [Fact]
    public void HoldThenRejected_RequestsRelease()
    {
        var transfer = NewTransfer();
        transfer.MarkFundsReserved(Now);

        transfer.RecordFraudDecision(FraudOutcome.Rejected, 100, Now);

        Assert.Equal(TransferStatus.FraudRejected, transfer.Status);
        var release = Assert.IsType<ReleaseRequested>(Assert.Single(transfer.DomainEvents));
        Assert.Equal(transfer.SourceAccountId, release.SourceAccountId);
        Assert.Equal(100, transfer.FraudScore);
    }

    [Fact]
    public void RejectedThenHold_RequestsReleaseWhenTheHoldArrives()
    {
        var transfer = NewTransfer();
        transfer.RecordFraudDecision(FraudOutcome.Rejected, 100, Now);

        transfer.MarkFundsReserved(Now);

        Assert.Equal(TransferStatus.FraudRejected, transfer.Status);
        Assert.IsType<ReleaseRequested>(Assert.Single(transfer.DomainEvents));
    }

    [Fact]
    public void Review_KeepsTheHoldAndRequestsNothing()
    {
        var transfer = NewTransfer();
        transfer.MarkFundsReserved(Now);

        transfer.RecordFraudDecision(FraudOutcome.Review, 70, Now);

        Assert.Equal(TransferStatus.FraudReview, transfer.Status);
        Assert.Empty(transfer.DomainEvents);
    }

    [Fact]
    public void DecisionAfterAFailedReservation_IsKeptButChangesNothing()
    {
        var transfer = NewTransfer();
        transfer.Fail("Account.InsufficientFunds", "Not enough money.", Now);
        transfer.ClearDomainEvents();

        var result = transfer.RecordFraudDecision(FraudOutcome.Rejected, 100, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransferStatus.Failed, transfer.Status);
        Assert.Equal(FraudOutcome.Rejected, transfer.FraudOutcome);
        Assert.Empty(transfer.DomainEvents);
    }

    [Fact]
    public void SameDecisionTwice_RequestsSettlementOnce()
    {
        var transfer = NewTransfer();
        transfer.MarkFundsReserved(Now);
        transfer.RecordFraudDecision(FraudOutcome.Approved, 0, Now);

        var again = transfer.RecordFraudDecision(FraudOutcome.Approved, 0, Now);
        var holdAgain = transfer.MarkFundsReserved(Now);

        Assert.True(again.IsSuccess);
        Assert.True(holdAgain.IsSuccess);
        Assert.Single(transfer.DomainEvents);
    }

    [Fact]
    public void ApprovedTransfer_EndsSettledAndAnnouncesItOnce()
    {
        var transfer = NewTransfer();
        transfer.MarkFundsReserved(Now);
        transfer.RecordFraudDecision(FraudOutcome.Approved, 0, Now);
        transfer.ClearDomainEvents();

        Assert.True(transfer.MarkSettled(Now).IsSuccess);
        Assert.True(transfer.MarkSettled(Now).IsSuccess);
        Assert.Equal(TransferStatus.Settled, transfer.Status);

        var completed = Assert.IsType<TransferCompleted>(Assert.Single(transfer.DomainEvents));
        Assert.Equal(transfer.Id, completed.TransferId);
        Assert.Equal("alice", completed.RequestedBy);
        Assert.Equal(transfer.DestinationAccountId, completed.DestinationAccountId);
        Assert.Equal(transfer.Amount, completed.Amount);
    }

    [Fact]
    public void RejectedTransfer_EndsReleasedAndAnnouncesTheFailureOnce()
    {
        var transfer = NewTransfer();
        transfer.MarkFundsReserved(Now);
        transfer.RecordFraudDecision(FraudOutcome.Rejected, 100, Now);
        transfer.ClearDomainEvents();

        Assert.True(transfer.MarkReleased(Now).IsSuccess);
        Assert.True(transfer.MarkReleased(Now).IsSuccess);
        Assert.Equal(TransferStatus.Released, transfer.Status);

        var failed = Assert.IsType<TransferFailed>(Assert.Single(transfer.DomainEvents));
        Assert.Equal(TransferStatus.Released, failed.Status);
        Assert.Equal(TransferErrors.FraudRejected.Code, failed.Reason);
    }

    [Fact]
    public void Settled_WithoutFraudApproval_IsRefused()
    {
        var transfer = NewTransfer();
        transfer.MarkFundsReserved(Now);
        transfer.RecordFraudDecision(FraudOutcome.Review, 70, Now);

        Assert.Equal(TransferErrors.InvalidStatusTransition, transfer.MarkSettled(Now).Error);
        Assert.Equal(TransferErrors.InvalidStatusTransition, transfer.MarkReleased(Now).Error);
        Assert.Equal(TransferStatus.FraudReview, transfer.Status);
        Assert.Empty(transfer.DomainEvents);
    }

    [Fact]
    public void DifferentDecision_IsRefused()
    {
        var transfer = NewTransfer();
        transfer.RecordFraudDecision(FraudOutcome.Approved, 0, Now);

        var result = transfer.RecordFraudDecision(FraudOutcome.Rejected, 100, Now);

        Assert.Equal(TransferErrors.FraudAlreadyDecided, result.Error);
        Assert.Equal(FraudOutcome.Approved, transfer.FraudOutcome);
    }
}
