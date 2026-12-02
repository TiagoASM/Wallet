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
}
