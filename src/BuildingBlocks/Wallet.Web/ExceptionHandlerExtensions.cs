using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Wallet.Web;

public static class ExceptionHandlerExtensions
{
    /// <summary>
    /// Unexpected exceptions become a 500 ProblemDetails. A request the framework could not read (malformed JSON,
    /// an id that is not a GUID) keeps its own status, so the client gets 400 instead of a misleading 500.
    /// Needs <c>AddProblemDetails()</c>.
    /// </summary>
    public static IApplicationBuilder UseApiExceptionHandler(this IApplicationBuilder app) =>
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
                ? badRequest.StatusCode
                : StatusCodes.Status500InternalServerError,
        });
}
