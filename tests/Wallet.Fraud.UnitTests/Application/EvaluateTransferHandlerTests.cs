using Wallet.Fraud.Application.Decisions;
using Wallet.Fraud.Application.Decisions.EvaluateTransfer;
using Wallet.Fraud.Domain.Decisions;

namespace Wallet.Fraud.UnitTests.Application;

public class EvaluateTransferHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Source = Guid.CreateVersion7();
    private static readonly Guid Destination = Guid.CreateVersion7();

    private readonly InMemoryFraudDecisionRepository _decisions = new();
    private readonly InMemoryRiskCounters _counters = new();
    private readonly InMemoryAccountOwners _accountOwners = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task LowRiskTransfer_IsApprovedStoredAndCounted()
    {
        var command = Command(amount: 100m);

        var decision = await Evaluate(command);

        Assert.Equal("Approved", decision.Outcome);
        var stored = Assert.Single(_decisions.Added);
        Assert.Equal(command.TransferId, stored.TransferId);
        Assert.IsType<FraudDecided>(Assert.Single(stored.DomainEvents));
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal(100m, Assert.Single(_counters.Approved).Value);
        Assert.Contains(("alice", Destination), _counters.Beneficiaries);
    }

    [Fact]
    public async Task RejectedTransfer_IsStoredButNotAddedToTheDailyTotal()
    {
        var decision = await Evaluate(Command(amount: 6_000m));

        Assert.Equal("Rejected", decision.Outcome);
        Assert.Contains(FraudRules.DailyLimit, decision.Reasons);
        Assert.Single(_decisions.Added);
        Assert.Empty(_counters.Approved);
        Assert.Empty(_counters.Beneficiaries);
    }

    [Fact]
    public async Task SameTransferTwice_ReturnsTheStoredDecisionWithoutScoringAgain()
    {
        var command = Command(amount: 100m);
        var first = await Evaluate(command);

        var second = await Evaluate(command);

        Assert.Equal(first, second);
        Assert.Single(_decisions.Added);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Single(_counters.Attempts);
        Assert.Equal(100m, Assert.Single(_counters.Approved).Value);
    }

    [Fact]
    public async Task FifthTransferInTenMinutes_GoesToReview()
    {
        for (var minute = 0; minute < 4; minute++)
        {
            await Evaluate(Command(amount: 10m, requestedAt: Now.AddMinutes(minute)));
        }

        var fifth = await Evaluate(Command(amount: 10m, requestedAt: Now.AddMinutes(4)));

        Assert.Equal("Review", fifth.Outcome);
        Assert.Equal([FraudRules.Velocity], fifth.Reasons);
    }

    [Fact]
    public async Task TransfersOlderThanTheWindow_DoNotCount()
    {
        for (var minute = 0; minute < 4; minute++)
        {
            await Evaluate(Command(amount: 10m, requestedAt: Now.AddMinutes(minute)));
        }

        var later = await Evaluate(Command(amount: 10m, requestedAt: Now.AddMinutes(11)));

        Assert.Equal("Approved", later.Outcome);
    }

    [Fact]
    public async Task ApprovedTransfersOfTheDay_AddUpTowardsTheDailyLimit()
    {
        _counters.Beneficiaries.Add(("alice", Destination));
        await Evaluate(Command(amount: 2_500m, requestedAt: Now));
        await Evaluate(Command(amount: 2_400m, requestedAt: Now.AddMinutes(30)));

        var overTheLimit = await Evaluate(Command(amount: 200m, requestedAt: Now.AddHours(1)));

        Assert.Contains(FraudRules.DailyLimit, overTheLimit.Reasons);
        Assert.Equal("Rejected", overTheLimit.Outcome);
    }

    [Fact]
    public async Task SecondLargeTransferToTheSameDestination_IsNoLongerANewBeneficiary()
    {
        var first = await Evaluate(Command(amount: 600m, requestedAt: Now));
        var second = await Evaluate(Command(amount: 600m, requestedAt: Now.AddMinutes(1)));

        Assert.Equal([FraudRules.NewBeneficiary], first.Reasons);
        Assert.Empty(second.Reasons);
    }

    [Fact]
    public async Task TransferToOwnAccount_IsApprovedWithoutScoringAndKeptOutOfTheCounters()
    {
        _accountOwners.Owners[Destination] = "alice";

        // 10,000 would be HighAmount + DailyLimit (Rejected) between two different people.
        var decision = await Evaluate(Command(amount: 10_000m));

        Assert.Equal("Approved", decision.Outcome);
        Assert.Equal(0, decision.Score);
        Assert.Equal([FraudRules.OwnAccounts], decision.Reasons);
        Assert.Single(_decisions.Added);
        Assert.Empty(_counters.Attempts);
        Assert.Empty(_counters.Approved);
        Assert.Empty(_counters.Beneficiaries);
    }

    [Fact]
    public async Task TransferToOwnAccountDeliveredAgain_StillStaysOutOfTheCounters()
    {
        _accountOwners.Owners[Destination] = "alice";
        var command = Command(amount: 10_000m);
        await Evaluate(command);

        await Evaluate(command);

        Assert.Empty(_counters.Approved);
        Assert.Empty(_counters.Beneficiaries);
    }

    [Fact]
    public async Task TransferToSomeoneElsesAccount_IsScoredAsUsual()
    {
        _accountOwners.Owners[Destination] = "bob";

        var decision = await Evaluate(Command(amount: 10_000m));

        Assert.Equal("Rejected", decision.Outcome);
        Assert.DoesNotContain(FraudRules.OwnAccounts, decision.Reasons);
    }

    [Fact]
    public async Task TransferToAnAccountFraudHasNotHeardOf_IsScoredAsUsual()
    {
        var decision = await Evaluate(Command(amount: 10_000m));

        Assert.Equal("Rejected", decision.Outcome);
    }

    [Fact]
    public async Task InvalidCurrency_FailsAndStoresNothing()
    {
        var result = await CreateHandler().Handle(Command(currency: "EURO"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Empty(_decisions.Added);
        Assert.Empty(_counters.Attempts);
    }

    private async Task<FraudDecisionDto> Evaluate(EvaluateTransferCommand command)
    {
        var result = await CreateHandler().Handle(command, TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private EvaluateTransferHandler CreateHandler() =>
        new(_decisions, _counters, _accountOwners, _unitOfWork, FraudPolicy.Default, new FixedTimeProvider(Now));

    private static EvaluateTransferCommand Command(
        decimal amount = 100m, DateTimeOffset? requestedAt = null, string currency = "EUR") =>
        new(Guid.CreateVersion7(), "alice", Source, Destination, amount, currency, requestedAt ?? Now);
}
