using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Application.Transfers.ReserveFunds;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Ledger.Application.Transfers.ReleaseHold;

/// <summary>Releases the transfer's hold, so the available balance is back to what it was. No posting is written.</summary>
public sealed class ReleaseHoldHandler(
    IAccountRepository accounts,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<ReleaseHoldCommand>
{
    public async Task<Result> Handle(ReleaseHoldCommand command, CancellationToken cancellationToken)
    {
        var source = await accounts.GetByIdAsync(new AccountId(command.SourceAccountId), cancellationToken);
        if (source is null)
        {
            return Result.Failure(ReservationErrors.SourceAccountNotFound);
        }

        // Already released (the request was delivered again): nothing more to do.
        var hold = source.Holds.SingleOrDefault(candidate => candidate.Reference == command.TransferId);
        if (hold?.Status == HoldStatus.Released)
        {
            return Result.Success();
        }

        var release = source.ReleaseHold(command.TransferId, timeProvider.GetUtcNow());
        if (release.IsFailure)
        {
            return release;
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Result.Failure(LedgerErrors.ConcurrencyConflict);
        }

        return Result.Success();
    }
}
