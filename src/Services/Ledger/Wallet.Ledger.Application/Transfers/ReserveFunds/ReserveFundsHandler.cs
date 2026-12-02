using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Ledger.Application.Transfers.ReserveFunds;

/// <summary>
/// Places a hold for the transfer on the source account. Payments cannot see accounts, so every account check of
/// a transfer happens here: the source belongs to the requester, the destination is a user account, the
/// currencies match and the available balance is enough.
/// </summary>
public sealed class ReserveFundsHandler(
    IAccountRepository accounts,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<ReserveFundsCommand>
{
    public async Task<Result> Handle(ReserveFundsCommand command, CancellationToken cancellationToken)
    {
        var source = await accounts.GetByIdAsync(new AccountId(command.SourceAccountId), cancellationToken);
        // Someone else's account gets the same answer as a missing one, so account ids cannot be probed.
        if (source is null || source.OwnerId != command.RequestedBy)
        {
            return Result.Failure(ReservationErrors.SourceAccountNotFound);
        }

        // Already reserved for this transfer (the event was delivered again): nothing more to do.
        if (source.Holds.Any(hold => hold.Reference == command.TransferId))
        {
            return Result.Success();
        }

        var destination = await accounts.GetByIdAsync(new AccountId(command.DestinationAccountId), cancellationToken);
        if (destination is null || destination.Type is not (AccountType.Customer or AccountType.Merchant))
        {
            return Result.Failure(ReservationErrors.DestinationAccountNotFound);
        }

        var currency = Currency.Create(command.Currency);
        if (currency.IsFailure || currency.Value != source.Currency || destination.Currency != source.Currency)
        {
            return Result.Failure(ReservationErrors.CurrencyMismatch);
        }

        var amount = Money.Create(command.Amount, currency.Value);
        if (amount.IsFailure)
        {
            return Result.Failure(amount.Error);
        }

        var hold = source.PlaceHold(command.TransferId, amount.Value, timeProvider.GetUtcNow());
        if (hold.IsFailure)
        {
            return hold;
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
