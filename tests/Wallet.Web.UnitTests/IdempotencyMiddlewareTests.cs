using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Web.Idempotency;

namespace Wallet.Web.UnitTests;

public class IdempotencyMiddlewareTests
{
    private readonly FakeIdempotencyStore _store = new();
    private int _endpointCalls;
    private int _endpointStatusCode = StatusCodes.Status200OK;

    [Fact]
    public async Task FirstRequest_RunsTheEndpointAndStoresTheResponse()
    {
        var response = await SendAsync(key: "key-1", body: """{"amount":25}""");

        Assert.Equal(1, _endpointCalls);
        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        Assert.Equal("response 1", response.Body);
        Assert.NotNull(_store.Records[("alice", "key-1")].CompletedAt);
    }

    [Fact]
    public async Task Retry_WithSameKeyAndBody_ReplaysTheResponseWithoutRunningTheEndpoint()
    {
        await SendAsync(key: "key-1", body: """{"amount":25}""");

        var retry = await SendAsync(key: "key-1", body: """{"amount":25}""");

        Assert.Equal(1, _endpointCalls);
        Assert.Equal(StatusCodes.Status200OK, retry.StatusCode);
        Assert.Equal("response 1", retry.Body);
        Assert.Equal("true", retry.Replayed);
    }

    [Fact]
    public async Task SameKey_WithDifferentBody_Returns422()
    {
        await SendAsync(key: "key-1", body: """{"amount":25}""");

        var response = await SendAsync(key: "key-1", body: """{"amount":99}""");

        Assert.Equal(1, _endpointCalls);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task SameKey_FromAnotherUser_IsIndependent()
    {
        await SendAsync(key: "key-1", body: """{"amount":25}""");

        var response = await SendAsync(key: "key-1", body: """{"amount":25}""", userId: "bob");

        Assert.Equal(2, _endpointCalls);
        Assert.Null(response.Replayed);
    }

    [Fact]
    public async Task SameKey_WhileTheFirstRequestIsStillRunning_Returns409()
    {
        // A probe request gives the hash of this body; then key-1 is put in the "started, not finished" state.
        var hash = (await SendAsync(key: "probe", body: """{"amount":25}""")).Hash;
        _store.Records[("alice", "key-1")] = IdempotencyRecord.Start("alice", "key-1", hash!, DateTimeOffset.UnixEpoch);

        var response = await SendAsync(key: "key-1", body: """{"amount":25}""");

        Assert.Equal(StatusCodes.Status409Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData(StatusCodes.Status500InternalServerError)]
    [InlineData(StatusCodes.Status409Conflict)]
    public async Task RetryableFailure_IsNotRemembered_SoTheSameKeyCanRunAgain(int statusCode)
    {
        _endpointStatusCode = statusCode;
        await SendAsync(key: "key-1", body: """{"amount":25}""");
        _endpointStatusCode = StatusCodes.Status200OK;

        var retry = await SendAsync(key: "key-1", body: """{"amount":25}""");

        Assert.Equal(2, _endpointCalls);
        Assert.Equal(StatusCodes.Status200OK, retry.StatusCode);
    }

    [Fact]
    public async Task BusinessError_IsRemembered_LikeASuccess()
    {
        _endpointStatusCode = StatusCodes.Status404NotFound;
        await SendAsync(key: "key-1", body: """{"amount":25}""");

        var retry = await SendAsync(key: "key-1", body: """{"amount":25}""");

        Assert.Equal(1, _endpointCalls);
        Assert.Equal(StatusCodes.Status404NotFound, retry.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task MissingKey_Returns400WithoutRunningTheEndpoint(string? key)
    {
        var response = await SendAsync(key: key, body: """{"amount":25}""");

        Assert.Equal(0, _endpointCalls);
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task EndpointWithoutIdempotency_PassesThrough()
    {
        var response = await SendAsync(key: null, body: "{}", idempotent: false);

        Assert.Equal(1, _endpointCalls);
        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
    }

    private async Task<SentResponse> SendAsync(string? key, string body, string userId = "alice", bool idempotent = true)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider(),
        };
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = "/accounts/1/deposits";
        context.Request.Headers["X-User-Id"] = userId;
        if (key is not null)
        {
            context.Request.Headers[IdempotencyMiddleware.HeaderName] = key;
        }

        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        var metadata = idempotent ? new EndpointMetadataCollection(new RequiresIdempotencyKey()) : EndpointMetadataCollection.Empty;
        context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, metadata, "deposit"));

        var middleware = new IdempotencyMiddleware(RunEndpointAsync, TimeProvider.System);
        await middleware.InvokeAsync(context, _store);

        var hash = key is null ? null : _store.LastHash;
        return new SentResponse(
            context.Response.StatusCode,
            Encoding.UTF8.GetString(responseBody.ToArray()),
            context.Response.Headers[IdempotencyMiddleware.ReplayedHeaderName].FirstOrDefault(),
            hash);
    }

    private async Task RunEndpointAsync(HttpContext context)
    {
        _endpointCalls++;

        // Proves the endpoint can still read the body after the middleware hashed it.
        using var reader = new StreamReader(context.Request.Body);
        Assert.NotEmpty(await reader.ReadToEndAsync());

        context.Response.StatusCode = _endpointStatusCode;
        context.Response.ContentType = "text/plain";
        await context.Response.WriteAsync($"response {_endpointCalls}");
    }

    private sealed record SentResponse(int StatusCode, string Body, string? Replayed, string? Hash);

    private sealed class FakeIdempotencyStore : IIdempotencyStore
    {
        public Dictionary<(string UserId, string Key), IdempotencyRecord> Records { get; } = [];

        public string? LastHash { get; private set; }

        public Task<IdempotencyRecord?> TryStartAsync(
            string userId, string key, string requestHash, DateTimeOffset now, CancellationToken cancellationToken)
        {
            LastHash = requestHash;
            if (Records.TryGetValue((userId, key), out var existing))
            {
                return Task.FromResult<IdempotencyRecord?>(existing);
            }

            Records[(userId, key)] = IdempotencyRecord.Start(userId, key, requestHash, now);
            return Task.FromResult<IdempotencyRecord?>(null);
        }

        public Task CompleteAsync(
            string userId, string key, int statusCode, string? contentType, string responseBody, DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            Records[(userId, key)].Complete(statusCode, contentType, responseBody, now);
            return Task.CompletedTask;
        }

        public Task ReleaseAsync(string userId, string key, CancellationToken cancellationToken)
        {
            Records.Remove((userId, key));
            return Task.CompletedTask;
        }
    }
}
