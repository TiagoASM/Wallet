using Wallet.Ledger.Application.Accounts.Deposit;
using Wallet.SharedKernel.Messaging;
using Microsoft.AspNetCore.Mvc;
using Wallet.Web;
using Wallet.Web.Idempotency;
using Wallet.Web.Identity;

namespace Wallet.Ledger.Api.Endpoints.Accounts;

/// <summary>Dev only (CLAUDE.md section 2.1): the endpoint does not exist outside the Development environment.</summary>
internal sealed class DepositEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        if (!app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            return;
        }

        app.MapPost("/accounts/{accountId:guid}/deposits", async (
                Guid accountId,
                DepositRequest request,
                // Checked by IdempotencyMiddleware; declared here so OpenAPI (and the Angular client) require it.
                [FromHeader(Name = IdempotencyMiddleware.HeaderName)] string idempotencyKey,
                ICommandHandler<DepositCommand, DepositResult> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.Handle(new DepositCommand(accountId, request.Amount), cancellationToken);

                return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.Problem(result);
            })
            .RequireUser()
            .RequireIdempotencyKey()
            .WithName("Deposit")
            .WithTags("Deposits (dev only)")
            .Produces<DepositResult>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    public sealed record DepositRequest(decimal Amount);
}
