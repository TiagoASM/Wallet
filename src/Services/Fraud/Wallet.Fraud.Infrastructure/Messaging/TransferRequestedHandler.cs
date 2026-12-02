using Wallet.Contracts.Transfers;
using Wallet.Fraud.Application.Decisions;
using Wallet.Fraud.Application.Decisions.EvaluateTransfer;
using Wallet.Messaging.Consumers;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Fraud.Infrastructure.Messaging;

/// <summary>
/// Scores every requested transfer. Runs next to Ledger's reservation (another consumer group reads the same topic),
/// so the decision does not wait for the hold. The decision leaves through the outbox as <c>fraud.decided</c>.
/// </summary>
internal sealed class TransferRequestedHandler(ICommandHandler<EvaluateTransferCommand, FraudDecisionDto> evaluate)
    : IIntegrationEventHandler<TransferRequested>
{
    public async Task HandleAsync(TransferRequested integrationEvent, CancellationToken cancellationToken)
    {
        var result = await evaluate.Handle(
            new EvaluateTransferCommand(
                integrationEvent.TransferId,
                integrationEvent.RequestedBy,
                integrationEvent.SourceAccountId,
                integrationEvent.DestinationAccountId,
                integrationEvent.Amount,
                integrationEvent.Currency,
                // When the user asked, not when Fraud got to it: a backlog must not change the velocity window.
                integrationEvent.OccurredAt),
            cancellationToken);

        // Only malformed data (e.g. an unknown currency) fails here: retried, then dead-lettered for a look.
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Transfer {integrationEvent.TransferId}: {result.Error.Code} {result.Error.Description}");
        }
    }
}
