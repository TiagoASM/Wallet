using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;

namespace Wallet.Payments.UnitTests;

public class TransferTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Source = Guid.CreateVersion7();
    private static readonly Guid Destination = Guid.CreateVersion7();

    private static Money Eur(decimal amount) => Money.Create(amount, Currency.Eur).Value;

    [Fact]
    public void Request_ValidTransfer_StartsPendingAndRaisesTransferRequested()
    {
        var result = Transfer.Request("alice", Source, Destination, Eur(25m), Now);

        Assert.True(result.IsSuccess);
        var transfer = result.Value;
        Assert.Equal(TransferStatus.Pending, transfer.Status);
        Assert.Equal("alice", transfer.RequestedBy);
        Assert.Equal(Eur(25m), transfer.Amount);
        Assert.Equal(Now, transfer.CreatedAt);

        var requested = Assert.IsType<TransferRequested>(Assert.Single(transfer.DomainEvents));
        Assert.Equal(transfer.Id, requested.TransferId);
        Assert.Equal("alice", requested.RequestedBy);
        Assert.Equal(Source, requested.SourceAccountId);
        Assert.Equal(Destination, requested.DestinationAccountId);
        Assert.Equal(Eur(25m), requested.Amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Request_WithoutRequester_Fails(string requestedBy)
    {
        var result = Transfer.Request(requestedBy, Source, Destination, Eur(25m), Now);

        Assert.Equal(TransferErrors.RequesterRequired, result.Error);
    }

    [Fact]
    public void Request_WithEmptyAccountId_Fails()
    {
        var result = Transfer.Request("alice", Guid.Empty, Destination, Eur(25m), Now);

        Assert.Equal(TransferErrors.AccountRequired, result.Error);
    }

    [Fact]
    public void Request_ToTheSameAccount_Fails()
    {
        var result = Transfer.Request("alice", Source, Source, Eur(25m), Now);

        Assert.Equal(TransferErrors.SameAccount, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Request_NonPositiveAmount_Fails(decimal amount)
    {
        var result = Transfer.Request("alice", Source, Destination, Eur(amount), Now);

        Assert.Equal(TransferErrors.AmountMustBePositive, result.Error);
    }

    [Fact]
    public void MarkFundsReserved_FromPending_MovesToFundsReserved()
    {
        var transfer = PendingTransfer();
        var later = Now.AddSeconds(2);

        var result = transfer.MarkFundsReserved(later);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransferStatus.FundsReserved, transfer.Status);
        Assert.Equal(later, transfer.UpdatedAt);
    }

    [Fact]
    public void MarkFundsReserved_Twice_IsHarmless()
    {
        var transfer = PendingTransfer();
        transfer.MarkFundsReserved(Now);

        var result = transfer.MarkFundsReserved(Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransferStatus.FundsReserved, transfer.Status);
    }

    [Fact]
    public void MarkFundsReserved_AfterFailing_IsRefused()
    {
        var transfer = PendingTransfer();
        transfer.Fail("Account.InsufficientFunds", "Not enough money.", Now);

        var result = transfer.MarkFundsReserved(Now);

        Assert.Equal(TransferErrors.InvalidStatusTransition, result.Error);
        Assert.Equal(TransferStatus.Failed, transfer.Status);
    }

    [Fact]
    public void Fail_FromPending_KeepsTheReason()
    {
        var transfer = PendingTransfer();

        var result = transfer.Fail("Account.InsufficientFunds", "Not enough money.", Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransferStatus.Failed, transfer.Status);
        Assert.Equal("Account.InsufficientFunds", transfer.FailureReason);
        Assert.Equal("Not enough money.", transfer.FailureDescription);

        var failed = Assert.Single(transfer.DomainEvents.OfType<TransferFailed>());
        Assert.Equal(TransferStatus.Failed, failed.Status);
        Assert.Equal("Account.InsufficientFunds", failed.Reason);
        Assert.Equal("Not enough money.", failed.Description);
        Assert.Equal("alice", failed.RequestedBy);
        Assert.Equal(Source, failed.SourceAccountId);
        Assert.Equal(Eur(25m), failed.Amount);
    }

    [Fact]
    public void Fail_Twice_IsHarmlessAndAnnouncedOnce()
    {
        var transfer = PendingTransfer();
        transfer.Fail("Account.InsufficientFunds", "Not enough money.", Now);

        var result = transfer.Fail("Account.InsufficientFunds", "Not enough money.", Now);

        Assert.True(result.IsSuccess);
        Assert.Single(transfer.DomainEvents.OfType<TransferFailed>());
    }

    [Fact]
    public void Fail_AfterFundsWereReserved_IsRefused()
    {
        var transfer = PendingTransfer();
        transfer.MarkFundsReserved(Now);

        var result = transfer.Fail("Account.InsufficientFunds", "Not enough money.", Now);

        Assert.Equal(TransferErrors.InvalidStatusTransition, result.Error);
        Assert.Null(transfer.FailureReason);
    }

    [Fact]
    public void Fail_WithoutAReason_IsRefused()
    {
        var transfer = PendingTransfer();

        var result = transfer.Fail(" ", "Something.", Now);

        Assert.Equal(TransferErrors.FailureReasonRequired, result.Error);
        Assert.Equal(TransferStatus.Pending, transfer.Status);
    }

    private static Transfer PendingTransfer() => Transfer.Request("alice", Source, Destination, Eur(25m), Now).Value;
}
