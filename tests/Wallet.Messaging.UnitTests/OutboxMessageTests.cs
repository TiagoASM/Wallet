using Wallet.Contracts;
using Wallet.Contracts.Ledger;
using Wallet.Messaging.Outbox;

namespace Wallet.Messaging.UnitTests;

public class OutboxMessageTests
{
    [Fact]
    public void From_StoresTheEventReadyToPublish()
    {
        var deposited = new FundsDeposited
        {
            OccurredAt = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero),
            CorrelationId = Guid.CreateVersion7(),
            TransactionId = Guid.CreateVersion7(),
            AccountId = Guid.CreateVersion7(),
            OwnerId = "alice",
            Amount = 250m,
            Currency = "EUR",
        };

        var message = OutboxMessage.From(Topics.FundsDeposited, deposited.AccountId.ToString(), deposited);

        Assert.Equal(deposited.EventId, message.Id);
        Assert.Equal("FundsDeposited", message.Type);
        Assert.Equal("ledger.funds-deposited", message.Topic);
        Assert.Equal(deposited.AccountId.ToString(), message.Key);
        Assert.Equal(deposited.OccurredAt, message.OccurredAt);
        Assert.Null(message.ProcessedAt);
        Assert.Equal(deposited, EventSerializer.Deserialize(message.Type, message.Payload));
    }
}
