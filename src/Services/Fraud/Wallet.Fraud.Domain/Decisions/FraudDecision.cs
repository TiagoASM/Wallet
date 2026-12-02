using Wallet.SharedKernel;

namespace Wallet.Fraud.Domain.Decisions;

/// <summary>
/// The decision on one transfer, kept for audit. Its id is the transfer id, so a transfer is decided only once and
/// a redelivered request gets the stored decision instead of a new one (CLAUDE.md section 2.3).
/// </summary>
public sealed class FraudDecision : AggregateRoot<Guid>
{
    private string[] _reasons;

    private FraudDecision(
        Guid transferId,
        string requestedBy,
        Guid sourceAccountId,
        Guid destinationAccountId,
        Money amount,
        RiskAssessment assessment,
        DateTimeOffset decidedAt)
        : base(transferId)
    {
        RequestedBy = requestedBy;
        SourceAccountId = sourceAccountId;
        DestinationAccountId = destinationAccountId;
        Amount = amount;
        Score = assessment.Score;
        Outcome = assessment.Outcome;
        _reasons = [.. assessment.Reasons];
        DecidedAt = decidedAt;
    }

    // Used by EF Core when loading a decision from the database; it then fills every property itself.
    private FraudDecision()
        : base(Guid.Empty)
    {
        RequestedBy = null!;
        Amount = null!;
        _reasons = [];
    }

    public Guid TransferId => Id;

    public string RequestedBy { get; }

    public Guid SourceAccountId { get; }

    public Guid DestinationAccountId { get; }

    public Money Amount { get; }

    public int Score { get; }

    public FraudOutcome Outcome { get; }

    /// <summary>The rules that fired (<see cref="FraudRules"/>); empty when none did.</summary>
    public IReadOnlyList<string> Reasons => _reasons;

    public DateTimeOffset DecidedAt { get; }

    /// <summary>Between two accounts of the requester: approved without scoring and kept out of the counters.</summary>
    public bool IsOwnAccountTransfer => _reasons.Contains(FraudRules.OwnAccounts);

    public static Result<FraudDecision> Decide(
        Guid transferId,
        string requestedBy,
        Guid sourceAccountId,
        Guid destinationAccountId,
        Money amount,
        RiskAssessment assessment,
        DateTimeOffset now)
    {
        if (transferId == Guid.Empty)
        {
            return FraudErrors.TransferRequired;
        }

        if (string.IsNullOrWhiteSpace(requestedBy))
        {
            return FraudErrors.RequesterRequired;
        }

        var decision = new FraudDecision(
            transferId, requestedBy, sourceAccountId, destinationAccountId, amount, assessment, now);
        decision.Raise(new FraudDecided(
            transferId, sourceAccountId, assessment.Outcome, assessment.Score, assessment.Reasons, now));

        return decision;
    }
}
