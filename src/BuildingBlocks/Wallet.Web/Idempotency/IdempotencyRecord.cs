namespace Wallet.Web.Idempotency;

/// <summary>
/// One <c>Idempotency-Key</c> used by one user: the fingerprint of the request and, once finished, the response
/// that is replayed for every retry. <see cref="CompletedAt"/> is null while the first request is still running.
/// </summary>
public sealed class IdempotencyRecord
{
    private IdempotencyRecord(string userId, string key, string requestHash, DateTimeOffset createdAt)
    {
        UserId = userId;
        Key = key;
        RequestHash = requestHash;
        CreatedAt = createdAt;
    }

    public string UserId { get; private init; }

    public string Key { get; private init; }

    /// <summary>SHA-256 of method, path and body: tells a retry apart from a different request with the same key.</summary>
    public string RequestHash { get; private init; }

    public DateTimeOffset CreatedAt { get; private init; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public int? StatusCode { get; private set; }

    public string? ContentType { get; private set; }

    public string? ResponseBody { get; private set; }

    public static IdempotencyRecord Start(string userId, string key, string requestHash, DateTimeOffset now) =>
        new(userId, key, requestHash, now);

    public void Complete(int statusCode, string? contentType, string responseBody, DateTimeOffset now)
    {
        StatusCode = statusCode;
        ContentType = contentType;
        ResponseBody = responseBody;
        CompletedAt = now;
    }
}
