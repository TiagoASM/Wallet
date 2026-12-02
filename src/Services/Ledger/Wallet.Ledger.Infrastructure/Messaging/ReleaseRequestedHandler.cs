using Wallet.Contracts.Transfers;
using Wallet.Ledger.Application.Transfers.ReleaseHold;
using Wallet.Messaging.Consumers;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Ledger.Infrastructure.Messaging;

/// <summary>
/// Fraud rejected a transfer whose funds are held: the hold is released (compensation). The release announces
/// itself through the HoldReleased domain event (outbox → <c>ledger.released</c>).
/// </summary>
internal sealed class ReleaseRequestedHandler(ICommandHandler<ReleaseHoldCommand> releaseHold)
    : IIntegrationEventHandler<ReleaseRequested>
{
    public async Task HandleAsync(ReleaseRequested integrationEvent, CancellationToken cancellationToken)
    {
        var result = await releaseHold.Handle(
            new ReleaseHoldCommand(integrationEvent.TransferId, integrationEvent.SourceAccountId), cancellationToken);

        // Payments only asks after the hold was placed, so any failure is either a concurrent change (worth a retry)
        // or a bug; the consumer retries and then dead-letters it.
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Transfer {integrationEvent.TransferId}: {result.Error.Code} {result.Error.Description}");
        }
    }
}
