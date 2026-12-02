using Wallet.Contracts;
using Wallet.Contracts.Transfers;
using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Application.Transfers.ReserveFunds;
using Wallet.Ledger.Infrastructure.Persistence;
using Wallet.Messaging.Consumers;
using Wallet.Messaging.Outbox;
using Wallet.SharedKernel.Messaging;
using ReservationFailed = Wallet.Contracts.Ledger.ReservationFailed;

namespace Wallet.Ledger.Infrastructure.Messaging;

/// <summary>
/// Turns <c>transfers.requested</c> into the ReserveFunds use case. A placed hold is announced through the domain
/// event FundsReserved; a refused one is announced here as ReservationFailed, because no aggregate changed.
/// </summary>
internal sealed class TransferRequestedHandler(
    ICommandHandler<ReserveFundsCommand> reserveFunds,
    LedgerDbContext dbContext,
    TimeProvider timeProvider) : IIntegrationEventHandler<TransferRequested>
{
    public async Task HandleAsync(TransferRequested integrationEvent, CancellationToken cancellationToken)
    {
        var result = await reserveFunds.Handle(
            new ReserveFundsCommand(
                integrationEvent.TransferId,
                integrationEvent.RequestedBy,
                integrationEvent.SourceAccountId,
                integrationEvent.DestinationAccountId,
                integrationEvent.Amount,
                integrationEvent.Currency),
            cancellationToken);

        if (result.IsSuccess)
        {
            return;
        }

        // Another operation changed the account at the same time: nothing was decided, so let the consumer retry.
        if (result.Error == LedgerErrors.ConcurrencyConflict)
        {
            throw new ConcurrencyConflictException(new InvalidOperationException(result.Error.Description));
        }

        // Saved by the consumer together with the inbox row.
        dbContext.Set<OutboxMessage>().Add(OutboxMessage.From(
            Topics.ReservationFailed,
            integrationEvent.SourceAccountId.ToString(),
            new ReservationFailed
            {
                OccurredAt = timeProvider.GetUtcNow(),
                CorrelationId = integrationEvent.TransferId,
                TransferId = integrationEvent.TransferId,
                Reason = result.Error.Code,
                Description = result.Error.Description,
            }));
    }
}
