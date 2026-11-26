using Wallet.Ledger.Application.Accounts.OpenAccount;
using Wallet.SharedKernel.Messaging;
using Wallet.Web;
using Wallet.Web.Identity;

namespace Wallet.Ledger.Api.Endpoints.Accounts;

internal sealed class OpenAccountEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/accounts", async (
                OpenAccountRequest? request,
                ICommandHandler<OpenAccountCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.Handle(new OpenAccountCommand(request?.Currency), cancellationToken);

                return result.IsSuccess
                    ? Results.CreatedAtRoute("GetAccount", new { accountId = result.Value }, new OpenAccountResponse(result.Value))
                    : ApiResults.Problem(result);
            })
            .RequireUser()
            .WithName("OpenAccount")
            .WithTags("Accounts")
            .Produces<OpenAccountResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    public sealed record OpenAccountRequest(string? Currency);

    public sealed record OpenAccountResponse(Guid Id);
}
