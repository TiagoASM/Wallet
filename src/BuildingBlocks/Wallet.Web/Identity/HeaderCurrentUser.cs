using Microsoft.AspNetCore.Http;
using Wallet.SharedKernel.Identity;

namespace Wallet.Web.Identity;

/// <summary>
/// TEMPORARY, testing only: takes the user from the X-User-Id header. This is not authentication.
/// Replace with an implementation that reads the Keycloak token (sub claim) in roadmap step 6.
/// </summary>
internal sealed class HeaderCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public const string HeaderName = "X-User-Id";

    public string UserId => TryRead(httpContextAccessor.HttpContext)
        ?? throw new InvalidOperationException($"No {HeaderName} header. Is the endpoint missing RequireUser()?");

    internal static string? TryRead(HttpContext? httpContext)
    {
        var value = httpContext?.Request.Headers[HeaderName].ToString().Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }
}
