using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Identity;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Payments.Application.Transfers.CreateTransfer;

/// <summary>
/// Stores the transfer as Pending; the outbox row written in the same save starts the saga. Whether the source
/// account belongs to the user and has the funds is decided later by Ledger, so this never answers "done".
/// </summary>
public sealed class CreateTransferHandler(
    ICurrentUser currentUser,
    ITransferRepository transfers,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateTransferCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateTransferCommand command, CancellationToken cancellationToken)
    {
        var currency = command.Currency is null ? Currency.Eur : Currency.Create(command.Currency);
        if (currency.IsFailure)
        {
            return currency.Error;
        }

        var amount = Money.Create(command.Amount, currency.Value);
        if (amount.IsFailure)
        {
            return amount.Error;
        }

        var transfer = Transfer.Request(
            currentUser.UserId, command.SourceAccountId, command.DestinationAccountId, amount.Value, timeProvider.GetUtcNow());
        if (transfer.IsFailure)
        {
            return transfer.Error;
        }

        transfers.Add(transfer.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return transfer.Value.Id.Value;
    }
}
