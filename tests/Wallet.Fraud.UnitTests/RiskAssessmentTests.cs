using Wallet.Fraud.Domain.Decisions;

namespace Wallet.Fraud.UnitTests;

public class RiskAssessmentTests
{
    private static readonly FraudPolicy Policy = FraudPolicy.Default;

    private static RiskAssessment Evaluate(
        decimal amount = 100m, int transfersInWindow = 1, decimal approvedToday = 0m, bool isNewBeneficiary = false) =>
        RiskAssessment.Evaluate(new RiskSignals(amount, transfersInWindow, approvedToday, isNewBeneficiary), Policy);

    [Fact]
    public void NoRuleFires_ScoreZeroAndApproved()
    {
        var assessment = Evaluate();

        Assert.Equal(0, assessment.Score);
        Assert.Equal(FraudOutcome.Approved, assessment.Outcome);
        Assert.Empty(assessment.Reasons);
    }

    [Theory]
    [InlineData(999.99, false)]
    [InlineData(1000, true)]
    public void HighAmount_FiresFrom1000(decimal amount, bool fires)
    {
        var assessment = Evaluate(amount: amount);

        Assert.Equal(fires, assessment.Reasons.Contains(FraudRules.HighAmount));
        Assert.Equal(fires ? 40 : 0, assessment.Score);
        // 40 points alone is below the review threshold of 50.
        Assert.Equal(FraudOutcome.Approved, assessment.Outcome);
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    public void Velocity_FiresFromTheFifthTransferInTheWindow(int transfers, bool fires)
    {
        var assessment = Evaluate(transfersInWindow: transfers);

        Assert.Equal(fires, assessment.Reasons.Contains(FraudRules.Velocity));
        Assert.Equal(fires ? FraudOutcome.Review : FraudOutcome.Approved, assessment.Outcome);
    }

    [Theory]
    [InlineData(4900, 100, false)]
    [InlineData(4900, 100.01, true)]
    public void DailyLimit_FiresWhenThisTransferGoesOver5000(decimal approvedToday, decimal amount, bool fires)
    {
        var assessment = Evaluate(amount: amount, approvedToday: approvedToday);

        Assert.Equal(fires, assessment.Reasons.Contains(FraudRules.DailyLimit));
        Assert.Equal(fires ? FraudOutcome.Rejected : FraudOutcome.Approved, assessment.Outcome);
    }

    [Theory]
    [InlineData(499.99, true, false)]
    [InlineData(500, true, true)]
    [InlineData(500, false, false)]
    public void NewBeneficiary_FiresForAnUnknownDestinationFrom500(decimal amount, bool isNew, bool fires)
    {
        var assessment = Evaluate(amount: amount, isNewBeneficiary: isNew);

        Assert.Equal(fires, assessment.Reasons.Contains(FraudRules.NewBeneficiary));
    }

    [Fact]
    public void HighAmountToANewBeneficiary_GoesToReview()
    {
        var assessment = Evaluate(amount: 1_000m, isNewBeneficiary: true);

        Assert.Equal(70, assessment.Score);
        Assert.Equal(FraudOutcome.Review, assessment.Outcome);
        Assert.Equal([FraudRules.HighAmount, FraudRules.NewBeneficiary], assessment.Reasons);
    }

    [Fact]
    public void EveryRule_IsCappedAt100AndRejected()
    {
        var assessment = Evaluate(amount: 6_000m, transfersInWindow: 9, isNewBeneficiary: true);

        Assert.Equal(100, assessment.Score);
        Assert.Equal(FraudOutcome.Rejected, assessment.Outcome);
        Assert.Equal(4, assessment.Reasons.Count);
    }

    [Fact]
    public void DefaultPolicy_HasNoProblems() => Assert.Empty(FraudPolicy.Default.Problems());

    [Fact]
    public void Policy_WithReviewAboveReject_IsReported() =>
        Assert.NotEmpty((FraudPolicy.Default with { ReviewScore = 90, RejectScore = 80 }).Problems());
}
