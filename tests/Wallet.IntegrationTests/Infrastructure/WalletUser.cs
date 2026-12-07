using System.Net;
using System.Net.Http.Json;

namespace Wallet.IntegrationTests.Infrastructure;

/// <summary>
/// One customer calling the APIs exactly as Postman or the Angular app does: plain HTTP, the X-User-Id header and an
/// Idempotency-Key on every request that moves money. Each test creates its own users (random ids), so the Redis
/// counters of one test never affect another.
/// </summary>
internal sealed class WalletUser(WalletSystem system, string? id = null)
{
    private static readonly string[] FinalStatuses = ["Settled", "Released", "Failed", "FraudReview"];

    public string Id { get; } = id ?? $"user-{Guid.NewGuid():N}";

    public async Task<Guid> OpenAccountAsync()
    {
        using var response = await SendAsync(system.Ledger, HttpMethod.Post, "/accounts", new { });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    public async Task DepositAsync(Guid accountId, decimal amount)
    {
        using var response = await SendAsync(
            system.Ledger, HttpMethod.Post, $"/accounts/{accountId}/deposits", new { amount }, idempotent: true);
        Assert.True(response.IsSuccessStatusCode, $"Deposit failed with {(int)response.StatusCode}.");
    }

    public async Task<AccountView> GetAccountAsync(Guid accountId)
    {
        using var response = await SendAsync(system.Ledger, HttpMethod.Get, $"/accounts/{accountId}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AccountView>())!;
    }

    /// <summary>Starts a transfer; the API answers 202 at once and the saga finishes in the background.</summary>
    public async Task<Guid> RequestTransferAsync(Guid sourceAccountId, Guid destinationAccountId, decimal amount)
    {
        using var response = await SendAsync(
            system.Payments,
            HttpMethod.Post,
            "/transfers",
            new { sourceAccountId, destinationAccountId, amount },
            idempotent: true);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    /// <summary>Polls the transfer, like the Angular screen will, until the saga stops moving it.</summary>
    public async Task<TransferView> WaitForTransferToFinishAsync(Guid transferId)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(90);

        while (true)
        {
            using var response = await SendAsync(system.Payments, HttpMethod.Get, $"/transfers/{transferId}");
            response.EnsureSuccessStatusCode();
            var transfer = (await response.Content.ReadFromJsonAsync<TransferView>())!;

            if (FinalStatuses.Contains(transfer.Status))
            {
                return transfer;
            }

            Assert.True(DateTimeOffset.UtcNow < deadline, $"Transfer still {transfer.Status} after 90 seconds.");
            await Task.Delay(TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken);
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string path, object? body = null, bool idempotent = false)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-User-Id", Id);

        if (idempotent)
        {
            request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private sealed record IdResponse(Guid Id);
}

internal sealed record AccountView(Guid Id, decimal Balance, decimal HeldAmount, decimal AvailableBalance);

internal sealed record TransferView(
    Guid Id, string Status, string? FailureReason, string? FraudOutcome, int? FraudScore);
