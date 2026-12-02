using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Payments.Application.Transfers.MarkFundsReserved;

public sealed class MarkFundsReservedHandler(
    ITransferRepository transfers,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<MarkFundsReservedCommand>
{
    public async Task<Result> Handle(MarkFundsReservedCommand command, CancellationToken cancellationToken)
    {
        var transfer = await transfers.GetByIdAsync(new TransferId(command.TransferId), cancellationToken);
        if (transfer is null)
        {
            return Result.Failure(TransferErrors.NotFound);
        }

        var result = transfer.MarkFundsReserved(timeProvider.GetUtcNow());
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
