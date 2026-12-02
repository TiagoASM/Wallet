using Wallet.Contracts.Fraud;
using Wallet.Messaging.Consumers;
using Wallet.Payments.Application.Transfers.RecordFraudDecision;
using Wallet.SharedKernel.Messaging;
using FraudOutcome = Wallet.Payments.Domain.Transfers.FraudOutcome;

namespace Wallet.Payments.Infrastructure.Messaging;

/// <summary>Fraud's verdict on a transfer: stored, and acted on once the hold is in place.</summary>
internal sealed class FraudDecidedHandler(ICommandHandler<RecordFraudDecisionCommand> recordFraudDecision)
    : IIntegrationEventHandler<FraudDecided>
{
    public async Task HandleAsync(FraudDecided integrationEvent, CancellationToken cancellationToken)
    {
        // The contract carries the outcome as text; an unknown value is a contract bug, so it ends in the DLQ.
        if (!Enum.TryParse<FraudOutcome>(integrationEvent.Outcome, ignoreCase: false, out var outcome))
        {
            throw new InvalidOperationException(
                $"Transfer {integrationEvent.TransferId}: unknown fraud outcome '{integrationEvent.Outcome}'.");
        }

        var result = await recordFraudDecision.Handle(
            new RecordFraudDecisionCommand(integrationEvent.TransferId, outcome, integrationEvent.Score),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Transfer {integrationEvent.TransferId}: {result.Error.Code} {result.Error.Description}");
        }
    }
}
