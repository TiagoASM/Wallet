namespace Wallet.Fraud.Domain.Decisions;

/// <summary>The result of scoring a transfer: total points (at most 100), the outcome and the rules that fired.</summary>
public sealed record RiskAssessment(int Score, FraudOutcome Outcome, IReadOnlyList<string> Reasons)
{
    /// <summary>A transfer between two accounts of the same user: no risk, so no rule is evaluated.</summary>
    public static RiskAssessment OwnAccounts { get; } = new(0, FraudOutcome.Approved, [FraudRules.OwnAccounts]);

    /// <summary>
    /// Adds the points of every rule that fires and turns the total into an outcome. Pure and deterministic, so an
    /// ML.NET model can later be added as one more rule without changing anything else.
    /// </summary>
    public static RiskAssessment Evaluate(RiskSignals signals, FraudPolicy policy)
    {
        var score = 0;
        var reasons = new List<string>();

        void Fire(string rule, int points)
        {
            score += points;
            reasons.Add(rule);
        }

        if (signals.Amount >= policy.HighAmountThreshold)
        {
            Fire(FraudRules.HighAmount, policy.HighAmountPoints);
        }

        if (signals.TransfersInWindow >= policy.VelocityMaxTransfers)
        {
            Fire(FraudRules.Velocity, policy.VelocityPoints);
        }

        if (signals.ApprovedToday + signals.Amount > policy.DailyLimit)
        {
            Fire(FraudRules.DailyLimit, policy.DailyLimitPoints);
        }

        if (signals.IsNewBeneficiary && signals.Amount >= policy.NewBeneficiaryMinAmount)
        {
            Fire(FraudRules.NewBeneficiary, policy.NewBeneficiaryPoints);
        }

        score = Math.Min(score, FraudPolicy.MaxScore);

        var outcome = score >= policy.RejectScore ? FraudOutcome.Rejected
            : score >= policy.ReviewScore ? FraudOutcome.Review
            : FraudOutcome.Approved;

        return new RiskAssessment(score, outcome, reasons);
    }
}
