using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Wallet.SharedKernel.Identity;

namespace Wallet.Web.Identity;

public static class CurrentUserExtensions
{
    /// <summary>TEMPORARY, testing only: registers <see cref="ICurrentUser"/> backed by the X-User-Id header.</summary>
    public static IServiceCollection AddHeaderCurrentUser(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HeaderCurrentUser>();
        return services;
    }

    /// <summary>
    /// Rejects the request with 401 when there is no current user. Will become RequireAuthorization() with Keycloak.
    /// </summary>
    public static TBuilder RequireUser<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(async (context, next) =>
            HeaderCurrentUser.TryRead(context.HttpContext) is null
                ? Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Unauthorized",
                    detail: $"Send the {HeaderCurrentUser.HeaderName} header (temporary until Keycloak).")
                : await next(context));
}
