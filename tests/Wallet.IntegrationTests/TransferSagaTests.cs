using Microsoft.Extensions.DependencyInjection;
using Wallet.Contracts;
using Wallet.Fraud.Application.Abstractions;
using Wallet.IntegrationTests.Infrastructure;

namespace Wallet.IntegrationTests;

/// <summary>
/// The saga of CLAUDE.md section 2.2 end to end, with real Oracle, Kafka and Redis: Payments, Ledger and Fraud only
/// talk through Kafka, and the test only talks to them over HTTP, like a real client.
/// </summary>
public sealed class TransferSagaTests(WalletSystem system) : IClassFixture<WalletSystem>
{
    [Fact]
    public async Task ApprovedTransfer_MovesTheMoneyAndAnnouncesIt()
    {
        var alice = new WalletUser(system);
        var bob = new WalletUser(system);
        var aliceAccount = await alice.OpenAccountAsync();
        var bobAccount = await bob.OpenAccountAsync();
        await alice.DepositAsync(aliceAccount, 500m);

        var transferId = await alice.RequestTransferAsync(aliceAccount, bobAccount, 100m);
        var transfer = await alice.WaitForTransferToFinishAsync(transferId);

        Assert.Equal("Settled", transfer.Status);
        Assert.Equal("Approved", transfer.FraudOutcome);

        var source = await alice.GetAccountAsync(aliceAccount);
        Assert.Equal(400m, source.Balance);
        Assert.Equal(0m, source.HeldAmount);
        Assert.Equal(100m, (await bob.GetAccountAsync(bobAccount)).Balance);

        var completed = await system.WaitForTransferEventAsync(Topics.TransfersCompleted, transferId);
        Assert.Equal(alice.Id, completed.GetProperty("requestedBy").GetString());
        Assert.Equal(100m, completed.GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task RejectedTransfer_GivesTheHeldMoneyBack()
    {
        var carol = new WalletUser(system);
        var dave = new WalletUser(system);
        var carolAccount = await carol.OpenAccountAsync();
        var daveAccount = await dave.OpenAccountAsync();
        await carol.DepositAsync(carolAccount, 10_000m);

        // HighAmount 40 + NewBeneficiary 30 + DailyLimit 80, capped at 100: Rejected.
        var transferId = await carol.RequestTransferAsync(carolAccount, daveAccount, 10_000m);
        var transfer = await carol.WaitForTransferToFinishAsync(transferId);

        Assert.Equal("Released", transfer.Status);
        Assert.Equal("Rejected", transfer.FraudOutcome);
        Assert.Equal(100, transfer.FraudScore);

        var source = await carol.GetAccountAsync(carolAccount);
        Assert.Equal(10_000m, source.Balance);
        Assert.Equal(0m, source.HeldAmount);
        Assert.Equal(10_000m, source.AvailableBalance);
        Assert.Equal(0m, (await dave.GetAccountAsync(daveAccount)).Balance);

        var failed = await system.WaitForTransferEventAsync(Topics.TransfersFailed, transferId);
        Assert.Equal("Released", failed.GetProperty("status").GetString());
        Assert.Equal("Transfer.FraudRejected", failed.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task TransferWithoutEnoughMoney_FailsAndMovesNothing()
    {
        var erin = new WalletUser(system);
        var frank = new WalletUser(system);
        var erinAccount = await erin.OpenAccountAsync();
        var frankAccount = await frank.OpenAccountAsync();
        await erin.DepositAsync(erinAccount, 50m);

        var transferId = await erin.RequestTransferAsync(erinAccount, frankAccount, 100m);
        var transfer = await erin.WaitForTransferToFinishAsync(transferId);

        Assert.Equal("Failed", transfer.Status);
        Assert.Equal("Account.InsufficientFunds", transfer.FailureReason);
        Assert.Equal(50m, (await erin.GetAccountAsync(erinAccount)).Balance);

        var failed = await system.WaitForTransferEventAsync(Topics.TransfersFailed, transferId);
        Assert.Equal("Failed", failed.GetProperty("status").GetString());
        Assert.Equal("Account.InsufficientFunds", failed.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task TransferBetweenOwnAccounts_IsApprovedWithoutScoring()
    {
        var grace = new WalletUser(system);
        var savings = await grace.OpenAccountAsync();
        var current = await grace.OpenAccountAsync();
        await grace.DepositAsync(savings, 10_000m);

        // Fraud learns who owns an account from ledger.account-opened, in parallel with everything else. Until then
        // the account is scored like a stranger's (the safe side), so wait for it to keep the test deterministic.
        await WaitUntilFraudKnowsAsync(current);

        var transferId = await grace.RequestTransferAsync(savings, current, 10_000m);
        var transfer = await grace.WaitForTransferToFinishAsync(transferId);

        Assert.Equal("Settled", transfer.Status);
        Assert.Equal("Approved", transfer.FraudOutcome);
        Assert.Equal(0, transfer.FraudScore);
        Assert.Equal(10_000m, (await grace.GetAccountAsync(current)).Balance);
    }

    private async Task WaitUntilFraudKnowsAsync(Guid accountId)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(60);
        while (true)
        {
            await using var scope = system.FraudServices.CreateAsyncScope();
            var owners = scope.ServiceProvider.GetRequiredService<IAccountOwners>();
            if (await owners.GetOwnerAsync(accountId, TestContext.Current.CancellationToken) is not null)
            {
                return;
            }

            Assert.True(DateTimeOffset.UtcNow < deadline, "Fraud never heard of the account.");
            await Task.Delay(TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken);
        }
    }
}
