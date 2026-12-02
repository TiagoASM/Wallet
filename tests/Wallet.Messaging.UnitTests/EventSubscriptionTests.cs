using Microsoft.Extensions.DependencyInjection;
using Wallet.Contracts;
using Wallet.Contracts.Transfers;
using Wallet.Messaging.Consumers;
using Wallet.Messaging.Inbox;

namespace Wallet.Messaging.UnitTests;

public class EventSubscriptionTests
{
    private static readonly TransferRequested Requested = new()
    {
        OccurredAt = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero),
        CorrelationId = Guid.CreateVersion7(),
        TransferId = Guid.CreateVersion7(),
        RequestedBy = "alice",
        SourceAccountId = Guid.CreateVersion7(),
        DestinationAccountId = Guid.CreateVersion7(),
        Amount = 10m,
        Currency = "EUR",
    };

    [Fact]
    public async Task AddEventHandler_RoutesTheEventToItsHandler()
    {
        var services = new ServiceCollection()
            .AddEventHandler<TransferRequested, RecordingHandler>(Topics.TransfersRequested)
            .BuildServiceProvider();

        var subscription = Assert.Single(services.GetServices<EventSubscription>());
        Assert.Equal(Topics.TransfersRequested, subscription.Topic);
        Assert.Equal(typeof(TransferRequested), subscription.EventType);
        Assert.Equal(nameof(RecordingHandler), subscription.Consumer);

        await using var scope = services.CreateAsyncScope();
        await subscription.Handle(scope.ServiceProvider, Requested, TestContext.Current.CancellationToken);

        Assert.Equal(Requested, Assert.Single(scope.ServiceProvider.GetRequiredService<RecordingHandler>().Received));
    }

    [Fact]
    public void InboxMessage_RecordsWhichHandlerProcessedWhichEvent()
    {
        var processedAt = new DateTimeOffset(2026, 12, 2, 11, 0, 0, TimeSpan.Zero);

        var message = InboxMessage.Create(Requested.EventId, nameof(RecordingHandler), "TransferRequested", processedAt);

        Assert.Equal(Requested.EventId, message.EventId);
        Assert.Equal(nameof(RecordingHandler), message.Consumer);
        Assert.Equal("TransferRequested", message.EventType);
        Assert.Equal(processedAt, message.ProcessedAt);
    }

    private sealed class RecordingHandler : IIntegrationEventHandler<TransferRequested>
    {
        public List<TransferRequested> Received { get; } = [];

        public Task HandleAsync(TransferRequested integrationEvent, CancellationToken cancellationToken)
        {
            Received.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }
}
