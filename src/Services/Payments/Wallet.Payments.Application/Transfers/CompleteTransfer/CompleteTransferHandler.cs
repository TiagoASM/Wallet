using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Payments.Application.Transfers.CompleteTransfer;

/// <summary>Moves the transfer to its final state, Settled or Released, once Ledger reports back.</summary>
public sealed class CompleteTransferHandler(
    ITransferRepository transfers,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CompleteTransferCommand>
{
    public async Task<Result> Handle(CompleteTransferCommand command, CancellationToken cancellationToken)
    {
        var transfer = await transfers.GetByIdAsync(new TransferId(command.TransferId), cancellationToken);
        if (transfer is null)
        {
            return Result.Failure(TransferErrors.NotFound);
        }

        var now = timeProvider.GetUtcNow();
        var result = command.Completion == TransferCompletion.Settled
            ? transfer.MarkSettled(now)
            : transfer.MarkReleased(now);
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
