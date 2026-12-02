using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Wallet.Web.Identity;

namespace Wallet.Web.Idempotency;

/// <summary>
/// Makes endpoints marked with <c>RequireIdempotencyKey()</c> safe to retry. The first request with a key runs and
/// its response is stored; a retry with the same key and the same body gets that stored response without running
/// the endpoint again; the same key with a different body gets 422.
/// </summary>
public sealed class IdempotencyMiddleware(RequestDelegate next, TimeProvider timeProvider)
{
    public const string HeaderName = "Idempotency-Key";
    public const string ReplayedHeaderName = "Idempotent-Replayed";
    public const int MaxKeyLength = 100;

    public async Task InvokeAsync(HttpContext context, IIdempotencyStore store)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<RequiresIdempotencyKey>() is null)
        {
            await next(context);
            return;
        }

        // TEMPORARY like the header user itself: becomes the Keycloak user. Without a user the endpoint answers 401.
        var userId = HeaderCurrentUser.TryRead(context);
        if (userId is null)
        {
            await next(context);
            return;
        }

        var key = context.Request.Headers[HeaderName].ToString().Trim();
        if (key.Length is 0 or > MaxKeyLength)
        {
            await Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid request",
                    detail: $"Send an {HeaderName} header (at most {MaxKeyLength} characters) so the request is safe to retry.")
                .ExecuteAsync(context);
            return;
        }

        var cancellationToken = context.RequestAborted;
        var requestHash = await HashRequestAsync(context.Request, cancellationToken);
        var existing = await store.TryStartAsync(userId, key, requestHash, timeProvider.GetUtcNow(), cancellationToken);

        if (existing is not null)
        {
            await AnswerFromExistingAsync(context, existing, requestHash);
            return;
        }

        await RunAndStoreAsync(context, store, userId, key, cancellationToken);
    }

    private static async Task AnswerFromExistingAsync(HttpContext context, IdempotencyRecord existing, string requestHash)
    {
        if (existing.RequestHash != requestHash)
        {
            await Results.Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "Idempotency key reused",
                    detail: $"This {HeaderName} was already used for a different request. Use a new key for a new operation.")
                .ExecuteAsync(context);
            return;
        }

        if (existing.CompletedAt is null)
        {
            await Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflict",
                    detail: "This request is still being processed. Try again in a moment.")
                .ExecuteAsync(context);
            return;
        }

        context.Response.StatusCode = existing.StatusCode!.Value;
        context.Response.ContentType = existing.ContentType;
        context.Response.Headers[ReplayedHeaderName] = "true";
        await context.Response.WriteAsync(existing.ResponseBody ?? string.Empty, context.RequestAborted);
    }

    private async Task RunAndStoreAsync(
        HttpContext context, IIdempotencyStore store, string userId, string key, CancellationToken cancellationToken)
    {
        // The response is written to memory first so it can be stored, then copied to the client.
        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await next(context);
        }
        catch
        {
            // Unexpected failure: nothing to replay, so the client may retry with the same key.
            await store.ReleaseAsync(userId, key, CancellationToken.None);
            throw;
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        var statusCode = context.Response.StatusCode;
        if (IsRetryable(statusCode))
        {
            await store.ReleaseAsync(userId, key, CancellationToken.None);
        }
        else
        {
            var responseBody = Encoding.UTF8.GetString(buffer.ToArray());
            // CancellationToken.None: once the work is done, its response must be stored even if the client left.
            await store.CompleteAsync(
                userId, key, statusCode, context.Response.ContentType, responseBody, timeProvider.GetUtcNow(), CancellationToken.None);
        }

        buffer.Position = 0;
        await buffer.CopyToAsync(originalBody, cancellationToken);
    }

    // 5xx and 409 (e.g. a concurrency conflict) changed nothing and are worth retrying, so they are not remembered.
    private static bool IsRetryable(int statusCode) =>
        statusCode >= StatusCodes.Status500InternalServerError || statusCode == StatusCodes.Status409Conflict;

    private static async Task<string> HashRequestAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        // Buffering lets the endpoint read the body again after it is hashed here.
        request.EnableBuffering();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes($"{request.Method} {request.Path}\n"));

        var chunk = new byte[8192];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            hash.AppendData(chunk, 0, read);
        }

        request.Body.Position = 0;
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
