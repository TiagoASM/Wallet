using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Identity;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Ledger.Application.Accounts.OpenAccount;

public sealed class OpenAccountHandler(
    ICurrentUser currentUser,
    IAccountRepository accounts,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<OpenAccountCommand, Guid>
{
    public async Task<Result<Guid>> Handle(OpenAccountCommand command, CancellationToken cancellationToken)
    {
        var currency = command.Currency is null ? Currency.Eur : Currency.Create(command.Currency);
        if (currency.IsFailure)
        {
            return currency.Error;
        }

        var account = Account.Open(AccountType.Customer, currentUser.UserId, currency.Value, timeProvider.GetUtcNow());
        if (account.IsFailure)
        {
            return account.Error;
        }

        accounts.Add(account.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return account.Value.Id.Value;
    }
}
