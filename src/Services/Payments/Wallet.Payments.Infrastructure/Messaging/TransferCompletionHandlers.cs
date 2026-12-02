using Wallet.Contracts.Ledger;
using Wallet.Messaging.Consumers;
using Wallet.Payments.Application.Transfers.CompleteTransfer;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Payments.Infrastructure.Messaging;

/// <summary>Ledger moved the money: the transfer is Settled.</summary>
internal sealed class TransferSettledHandler(ICommandHandler<CompleteTransferCommand> completeTransfer)
    : IIntegrationEventHandler<TransferSettled>
{
    public Task HandleAsync(TransferSettled integrationEvent, CancellationToken cancellationToken) =>
        CompletionGuard.CompleteAsync(completeTransfer, integrationEvent.TransferId, TransferCompletion.Settled, cancellationToken);
}

/// <summary>Ledger released the hold of a rejected transfer: the transfer is Released.</summary>
internal sealed class HoldReleasedHandler(ICommandHandler<CompleteTransferCommand> completeTransfer)
    : IIntegrationEventHandler<HoldReleased>
{
    public Task HandleAsync(HoldReleased integrationEvent, CancellationToken cancellationToken) =>
        CompletionGuard.CompleteAsync(completeTransfer, integrationEvent.TransferId, TransferCompletion.Released, cancellationToken);
}

internal static class CompletionGuard
{
    public static async Task CompleteAsync(
        ICommandHandler<CompleteTransferCommand> completeTransfer,
        Guid transferId,
        TransferCompletion completion,
        CancellationToken cancellationToken)
    {
        var result = await completeTransfer.Handle(new CompleteTransferCommand(transferId, completion), cancellationToken);

        // Unknown transfer or a status that cannot take this answer: a bug, so the consumer retries and then dead-letters it.
        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Transfer {transferId}: {result.Error.Code} {result.Error.Description}");
        }
    }
}
