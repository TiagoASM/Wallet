using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Wallet.Web.Idempotency;

/// <summary>Endpoint metadata that turns on <see cref="IdempotencyMiddleware"/> for that endpoint.</summary>
public sealed class RequiresIdempotencyKey;

public static class IdempotencyExtensions
{
    /// <summary>Stores idempotency records in <typeparamref name="TDbContext"/> (which must apply <see cref="IdempotencyRecordConfiguration"/>).</summary>
    public static IServiceCollection AddIdempotency<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext =>
        services.AddSingleton<IIdempotencyStore, EfIdempotencyStore<TDbContext>>();

    /// <summary>Place after <c>UseExceptionHandler</c> and before the endpoints are mapped.</summary>
    public static IApplicationBuilder UseIdempotency(this IApplicationBuilder app) =>
        app.UseMiddleware<IdempotencyMiddleware>();

    /// <summary>
    /// Every endpoint that moves money calls this: the request must carry an <c>Idempotency-Key</c> header.
    /// Also documents the header in OpenAPI (through the endpoint's <c>[FromHeader]</c> parameter).
    /// </summary>
    public static RouteHandlerBuilder RequireIdempotencyKey(this RouteHandlerBuilder builder) =>
        builder
            .WithMetadata(new RequiresIdempotencyKey())
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
}
