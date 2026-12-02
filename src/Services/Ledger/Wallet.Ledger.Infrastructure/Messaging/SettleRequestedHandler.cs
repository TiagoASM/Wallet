using Wallet.Contracts.Transfers;
using Wallet.Ledger.Application.Transfers.SettleTransfer;
using Wallet.Messaging.Consumers;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Ledger.Infrastructure.Messaging;

/// <summary>
/// Fraud approved a transfer whose funds are held: the money moves. The settlement announces itself through the
/// TransferSettled domain event (outbox → <c>ledger.settled</c>).
/// </summary>
internal sealed class SettleRequestedHandler(ICommandHandler<SettleTransferCommand> settleTransfer)
    : IIntegrationEventHandler<SettleRequested>
{
    public async Task HandleAsync(SettleRequested integrationEvent, CancellationToken cancellationToken)
    {
        var result = await settleTransfer.Handle(
            new SettleTransferCommand(integrationEvent.TransferId, integrationEvent.SourceAccountId, integrationEvent.DestinationAccountId),
            cancellationToken);

        // Payments only asks after the hold was placed, so any failure is either a concurrent change (worth a retry)
        // or a bug; the consumer retries and then dead-letters it.
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Transfer {integrationEvent.TransferId}: {result.Error.Code} {result.Error.Description}");
        }
    }
}
