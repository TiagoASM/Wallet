using Wallet.Fraud.Application.Abstractions;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Fraud.Application.Accounts.RecordAccountOwner;

public sealed class RecordAccountOwnerHandler(IAccountOwners accountOwners, IUnitOfWork unitOfWork)
    : ICommandHandler<RecordAccountOwnerCommand>
{
    public async Task<Result> Handle(RecordAccountOwnerCommand command, CancellationToken cancellationToken)
    {
        // Already known (e.g. published again by Ledger's catch-up): accounts never change owner.
        if (await accountOwners.GetOwnerAsync(command.AccountId, cancellationToken) is not null)
        {
            return Result.Success();
        }

        accountOwners.Add(command.AccountId, command.OwnerId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
