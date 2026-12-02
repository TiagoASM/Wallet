using StackExchange.Redis;
using Wallet.Fraud.Application.Abstractions;
using Wallet.SharedKernel;

namespace Wallet.Fraud.Infrastructure.Redis;

/// <summary>
/// The rule counters in Redis. Three kinds of key, all per user:
/// <list type="bullet">
/// <item><c>fraud:velocity:{user}</c> sorted set: member = transfer id, score = request time (Unix ms).</item>
/// <item><c>fraud:approved:{user}:{currency}:{yyyyMMdd}</c> hash: field = transfer id, value = amount in cents.</item>
/// <item><c>fraud:beneficiaries:{user}</c> set of destination account ids.</item>
/// </list>
/// Members and fields are transfer ids, so writing the same transfer again overwrites instead of adding.
/// </summary>
internal sealed class RedisRiskCounters(IConnectionMultiplexer redis) : IRiskCounters
{
    // Long enough to cover a day that started yesterday in another time zone; Redis deletes the key afterwards.
    private static readonly TimeSpan ApprovedTotalLifetime = TimeSpan.FromDays(2);

    private IDatabase Database => redis.GetDatabase();

    public async Task<int> RecordAttemptAndCountRecentAsync(
        string userId, Guid transferId, DateTimeOffset requestedAt, TimeSpan window, CancellationToken cancellationToken)
    {
        var key = VelocityKey(userId);
        var now = requestedAt.ToUnixTimeMilliseconds();
        var windowStart = now - (long)window.TotalMilliseconds;

        // MULTI/EXEC: the four commands run together, so no other client sees the set half-updated.
        var transaction = Database.CreateTransaction();
        _ = transaction.SortedSetAddAsync(key, transferId.ToString(), now);
        _ = transaction.SortedSetRemoveRangeByScoreAsync(key, double.NegativeInfinity, windowStart);
        var count = transaction.SortedSetLengthAsync(key, windowStart, now, Exclude.Start);
        _ = transaction.KeyExpireAsync(key, window * 2);
        await transaction.ExecuteAsync();

        return (int)await count;
    }

    public async Task<decimal> GetApprovedOnAsync(
        string userId, Currency currency, DateOnly day, CancellationToken cancellationToken)
    {
        var values = await Database.HashValuesAsync(ApprovedKey(userId, currency, day));
        return values.Sum(value => (long)value) / 100m;
    }

    public Task<bool> IsKnownBeneficiaryAsync(string userId, Guid destinationAccountId, CancellationToken cancellationToken) =>
        Database.SetContainsAsync(BeneficiariesKey(userId), destinationAccountId.ToString());

    public async Task RecordApprovedAsync(
        string userId, Guid transferId, Guid destinationAccountId, Money amount, DateOnly day, CancellationToken cancellationToken)
    {
        var approvedKey = ApprovedKey(userId, amount.Currency, day);

        var transaction = Database.CreateTransaction();
        _ = transaction.HashSetAsync(approvedKey, transferId.ToString(), ToCents(amount.Amount));
        _ = transaction.KeyExpireAsync(approvedKey, ApprovedTotalLifetime);
        _ = transaction.SetAddAsync(BeneficiariesKey(userId), destinationAccountId.ToString());
        await transaction.ExecuteAsync();
    }

    // Money allows 4 decimals but Redis keeps cents: rounding up means the daily limit can only be reached early, never late.
    private static long ToCents(decimal amount) => (long)decimal.Ceiling(amount * 100m);

    private static RedisKey VelocityKey(string userId) => $"fraud:velocity:{userId}";

    private static RedisKey ApprovedKey(string userId, Currency currency, DateOnly day) =>
        $"fraud:approved:{userId}:{currency.Code}:{day:yyyyMMdd}";

    private static RedisKey BeneficiariesKey(string userId) => $"fraud:beneficiaries:{userId}";
}
