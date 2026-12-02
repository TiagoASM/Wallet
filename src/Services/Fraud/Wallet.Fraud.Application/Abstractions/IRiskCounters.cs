using Wallet.SharedKernel;

namespace Wallet.Fraud.Application.Abstractions;

/// <summary>
/// Per-user counters the rules read, kept in Redis. Every write is keyed by the transfer id, so writing the same
/// transfer twice (a redelivered event) never counts it twice.
/// </summary>
public interface IRiskCounters
{
    /// <summary>Records the transfer attempt (approved or not) and returns how many the user made inside the window, this one included.</summary>
    Task<int> RecordAttemptAndCountRecentAsync(
        string userId, Guid transferId, DateTimeOffset requestedAt, TimeSpan window, CancellationToken cancellationToken);

    /// <summary>What the user had approved on <paramref name="day"/> (UTC) in <paramref name="currency"/>.</summary>
    Task<decimal> GetApprovedOnAsync(string userId, Currency currency, DateOnly day, CancellationToken cancellationToken);

    /// <summary>True when the user already had a transfer to this destination approved.</summary>
    Task<bool> IsKnownBeneficiaryAsync(string userId, Guid destinationAccountId, CancellationToken cancellationToken);

    /// <summary>Adds an approved transfer to the day's total and remembers its destination as a known beneficiary.</summary>
    Task RecordApprovedAsync(
        string userId, Guid transferId, Guid destinationAccountId, Money amount, DateOnly day, CancellationToken cancellationToken);
}
