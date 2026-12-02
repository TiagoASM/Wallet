using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Application.Transfers.ReserveFunds;
using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Ledger.Application.Transfers.SettleTransfer;

/// <summary>
/// Writes the transfer's two postings (debit source, credit destination) and consumes its hold, in one save.
/// The amount is the held amount, so exactly what was reserved is moved.
/// </summary>
public sealed class SettleTransferHandler(
    IAccountRepository accounts,
    ILedgerTransactionRepository transactions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<SettleTransferCommand>
{
    public async Task<Result> Handle(SettleTransferCommand command, CancellationToken cancellationToken)
    {
        var source = await accounts.GetByIdAsync(new AccountId(command.SourceAccountId), cancellationToken);
        if (source is null)
        {
            return Result.Failure(ReservationErrors.SourceAccountNotFound);
        }

        var hold = source.Holds.SingleOrDefault(candidate => candidate.Reference == command.TransferId);
        if (hold is null)
        {
            return Result.Failure(AccountErrors.HoldNotFound);
        }

        // Already settled (the request was delivered again): the money moved once, nothing more to do.
        if (hold.Status == HoldStatus.Consumed)
        {
            return Result.Success();
        }

        var destination = await accounts.GetByIdAsync(new AccountId(command.DestinationAccountId), cancellationToken);
        if (destination is null)
        {
            return Result.Failure(ReservationErrors.DestinationAccountNotFound);
        }

        var settlement = LedgerTransaction.Settle(source, destination, command.TransferId, timeProvider.GetUtcNow());
        if (settlement.IsFailure)
        {
            return Result.Failure(settlement.Error);
        }

        transactions.Add(settlement.Value);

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
