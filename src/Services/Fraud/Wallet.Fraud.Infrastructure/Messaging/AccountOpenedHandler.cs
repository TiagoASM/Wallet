using Wallet.Contracts.Ledger;
using Wallet.Fraud.Application.Accounts.RecordAccountOwner;
using Wallet.Messaging.Consumers;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Fraud.Infrastructure.Messaging;

/// <summary>Keeps Fraud's account → owner list in step with Ledger, to recognise transfers between a user's own accounts.</summary>
internal sealed class AccountOpenedHandler(ICommandHandler<RecordAccountOwnerCommand> recordAccountOwner)
    : IIntegrationEventHandler<AccountOpened>
{
    public async Task HandleAsync(AccountOpened integrationEvent, CancellationToken cancellationToken)
    {
        var result = await recordAccountOwner.Handle(
            new RecordAccountOwnerCommand(integrationEvent.AccountId, integrationEvent.OwnerId), cancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Account {integrationEvent.AccountId}: {result.Error.Code} {result.Error.Description}");
        }
    }
}
