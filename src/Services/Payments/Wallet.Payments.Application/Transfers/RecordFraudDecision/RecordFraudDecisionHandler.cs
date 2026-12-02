using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Payments.Application.Transfers.RecordFraudDecision;

/// <summary>
/// Stores Fraud's verdict on the transfer. When the hold is already in place, the transfer raises the next request
/// (settle or release), which the save turns into an outbox message for Ledger.
/// </summary>
public sealed class RecordFraudDecisionHandler(
    ITransferRepository transfers,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RecordFraudDecisionCommand>
{
    public async Task<Result> Handle(RecordFraudDecisionCommand command, CancellationToken cancellationToken)
    {
        var transfer = await transfers.GetByIdAsync(new TransferId(command.TransferId), cancellationToken);
        if (transfer is null)
        {
            return Result.Failure(TransferErrors.NotFound);
        }

        var result = transfer.RecordFraudDecision(command.Outcome, command.Score, timeProvider.GetUtcNow());
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
