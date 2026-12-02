using Wallet.Contracts.Ledger;
using Wallet.Messaging.Consumers;
using Wallet.Payments.Application.Transfers.FailTransfer;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Payments.Infrastructure.Messaging;

/// <summary>Ledger refused the transfer: it moves from Pending to Failed, keeping Ledger's reason.</summary>
internal sealed class ReservationFailedHandler(ICommandHandler<FailTransferCommand> failTransfer)
    : IIntegrationEventHandler<ReservationFailed>
{
    public async Task HandleAsync(ReservationFailed integrationEvent, CancellationToken cancellationToken)
    {
        var result = await failTransfer.Handle(
            new FailTransferCommand(integrationEvent.TransferId, integrationEvent.Reason, integrationEvent.Description),
            cancellationToken);

        // Unknown transfer or a status that cannot take this answer: a bug, so the consumer retries and then dead-letters it.
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Transfer {integrationEvent.TransferId}: {result.Error.Code} {result.Error.Description}");
        }
    }
}
