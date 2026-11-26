using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Identity;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Ledger.Application.Accounts.Deposit;

public sealed class DepositHandler(
    ICurrentUser currentUser,
    IAccountRepository accounts,
    ILedgerTransactionRepository transactions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<DepositCommand, DepositResult>
{
    public async Task<Result<DepositResult>> Handle(DepositCommand command, CancellationToken cancellationToken)
    {
        var destination = await accounts.GetByIdAsync(new AccountId(command.AccountId), cancellationToken);
        if (destination is null || destination.OwnerId != currentUser.UserId)
        {
            return AccountErrors.NotFound;
        }

        var amount = Money.Create(command.Amount, destination.Currency);
        if (amount.IsFailure)
        {
            return amount.Error;
        }

        var clearing = await accounts.GetClearingAccountAsync(destination.Currency, cancellationToken);
        if (clearing is null)
        {
            return LedgerErrors.DepositCurrencyNotSupported;
        }

        var deposit = LedgerTransaction.Deposit(clearing, destination, amount.Value, timeProvider.GetUtcNow());
        if (deposit.IsFailure)
        {
            return deposit.Error;
        }

        transactions.Add(deposit.Value);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return LedgerErrors.ConcurrencyConflict;
        }

        return new DepositResult(deposit.Value.Id.Value, destination.Balance.Amount, destination.AvailableBalance.Amount);
    }
}
