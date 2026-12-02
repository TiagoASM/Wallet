namespace Wallet.Web.Idempotency;

public interface IIdempotencyStore
{
    /// <summary>
    /// Claims the key for this request. Returns <c>null</c> when the key is new (the caller now owns it),
    /// or the record that already exists for it (finished, or still running).
    /// </summary>
    Task<IdempotencyRecord?> TryStartAsync(
        string userId, string key, string requestHash, DateTimeOffset now, CancellationToken cancellationToken);

    Task CompleteAsync(
        string userId, string key, int statusCode, string? contentType, string responseBody, DateTimeOffset now,
        CancellationToken cancellationToken);

    /// <summary>Forgets the key, so the client can retry with it (used when the request failed in a retryable way).</summary>
    Task ReleaseAsync(string userId, string key, CancellationToken cancellationToken);
}
