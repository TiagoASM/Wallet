using Wallet.Contracts.Ledger;
using Wallet.Messaging.Consumers;
using Wallet.Payments.Application.Transfers.MarkFundsReserved;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Payments.Infrastructure.Messaging;

/// <summary>Ledger blocked the money: the transfer moves from Pending to FundsReserved.</summary>
internal sealed class FundsReservedHandler(ICommandHandler<MarkFundsReservedCommand> markFundsReserved)
    : IIntegrationEventHandler<FundsReserved>
{
    public async Task HandleAsync(FundsReserved integrationEvent, CancellationToken cancellationToken)
    {
        var result = await markFundsReserved.Handle(new MarkFundsReservedCommand(integrationEvent.TransferId), cancellationToken);

        // Unknown transfer or a status that cannot take this answer: a bug, so the consumer retries and then dead-letters it.
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Transfer {integrationEvent.TransferId}: {result.Error.Code} {result.Error.Description}");
        }
    }
}
