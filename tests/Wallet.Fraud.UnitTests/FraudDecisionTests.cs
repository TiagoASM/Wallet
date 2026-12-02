using Wallet.Fraud.Domain.Decisions;
using Wallet.SharedKernel;

namespace Wallet.Fraud.UnitTests;

public class FraudDecisionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly Money Amount = Money.Create(1_000m, Currency.Eur).Value;
    private static readonly RiskAssessment Review = new(70, FraudOutcome.Review, [FraudRules.HighAmount, FraudRules.NewBeneficiary]);

    [Fact]
    public void Decide_KeepsTheAssessmentAndRaisesFraudDecided()
    {
        var transferId = Guid.CreateVersion7();
        var source = Guid.CreateVersion7();

        var decision = FraudDecision.Decide(transferId, "alice", source, Guid.CreateVersion7(), Amount, Review, Now).Value;

        Assert.Equal(transferId, decision.TransferId);
        Assert.Equal(70, decision.Score);
        Assert.Equal(FraudOutcome.Review, decision.Outcome);
        Assert.Equal([FraudRules.HighAmount, FraudRules.NewBeneficiary], decision.Reasons);

        var decided = Assert.IsType<FraudDecided>(Assert.Single(decision.DomainEvents));
        Assert.Equal(transferId, decided.TransferId);
        Assert.Equal(source, decided.SourceAccountId);
        Assert.Equal(FraudOutcome.Review, decided.Outcome);
    }

    [Fact]
    public void Decide_WithoutTransfer_Fails() =>
        Assert.Equal(
            FraudErrors.TransferRequired,
            FraudDecision.Decide(Guid.Empty, "alice", Guid.CreateVersion7(), Guid.CreateVersion7(), Amount, Review, Now).Error);

    [Fact]
    public void Decide_WithoutRequester_Fails() =>
        Assert.Equal(
            FraudErrors.RequesterRequired,
            FraudDecision.Decide(Guid.CreateVersion7(), " ", Guid.CreateVersion7(), Guid.CreateVersion7(), Amount, Review, Now).Error);
}
