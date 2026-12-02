using Wallet.Fraud.Application.Abstractions;
using Wallet.Fraud.Domain.Decisions;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Fraud.Application.Decisions.EvaluateTransfer;

/// <summary>
/// Reads the counters, scores the transfer, stores the decision (with its outbox event) and then updates the
/// counters an approval affects. A transfer already decided gets its stored decision back, never a new score.
/// </summary>
public sealed class EvaluateTransferHandler(
    IFraudDecisionRepository decisions,
    IRiskCounters counters,
    IUnitOfWork unitOfWork,
    FraudPolicy policy,
    TimeProvider timeProvider) : ICommandHandler<EvaluateTransferCommand, FraudDecisionDto>
{
    public async Task<Result<FraudDecisionDto>> Handle(EvaluateTransferCommand command, CancellationToken cancellationToken)
    {
        var currency = Currency.Create(command.Currency);
        if (currency.IsFailure)
        {
            return currency.Error;
        }

        var amount = Money.Create(command.Amount, currency.Value);
        if (amount.IsFailure)
        {
            return amount.Error;
        }

        var day = DateOnly.FromDateTime(command.RequestedAt.UtcDateTime);

        var existing = await decisions.GetByTransferIdAsync(command.TransferId, cancellationToken);
        if (existing is not null)
        {
            // A crash may have happened after saving the decision but before updating Redis; the writes are
            // idempotent, so repeating them is safe and closes that gap.
            await RecordIfApprovedAsync(existing, day, cancellationToken);
            return ToDto(existing);
        }

        var transfersInWindow = await counters.RecordAttemptAndCountRecentAsync(
            command.RequestedBy, command.TransferId, command.RequestedAt, policy.VelocityWindow, cancellationToken);
        var approvedToday = await counters.GetApprovedOnAsync(command.RequestedBy, currency.Value, day, cancellationToken);
        var isKnownBeneficiary = await counters.IsKnownBeneficiaryAsync(
            command.RequestedBy, command.DestinationAccountId, cancellationToken);

        var assessment = RiskAssessment.Evaluate(
            new RiskSignals(command.Amount, transfersInWindow, approvedToday, !isKnownBeneficiary), policy);

        var decision = FraudDecision.Decide(
            command.TransferId,
            command.RequestedBy,
            command.SourceAccountId,
            command.DestinationAccountId,
            amount.Value,
            assessment,
            timeProvider.GetUtcNow());
        if (decision.IsFailure)
        {
            return decision.Error;
        }

        decisions.Add(decision.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await RecordIfApprovedAsync(decision.Value, day, cancellationToken);
        return ToDto(decision.Value);
    }

    private Task RecordIfApprovedAsync(FraudDecision decision, DateOnly day, CancellationToken cancellationToken) =>
        decision.Outcome == FraudOutcome.Approved
            ? counters.RecordApprovedAsync(
                decision.RequestedBy, decision.TransferId, decision.DestinationAccountId, decision.Amount, day, cancellationToken)
            : Task.CompletedTask;

    private static FraudDecisionDto ToDto(FraudDecision decision) =>
        new(decision.TransferId, decision.Outcome.ToString(), decision.Score, decision.Reasons);
}
