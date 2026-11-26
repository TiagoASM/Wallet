using Wallet.Ledger.Application.Accounts;
using Wallet.Ledger.Application.Accounts.GetMyAccounts;
using Wallet.SharedKernel.Messaging;
using Wallet.Web;
using Wallet.Web.Identity;

namespace Wallet.Ledger.Api.Endpoints.Accounts;

internal sealed class GetMyAccountsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/accounts", async (
                IQueryHandler<GetMyAccountsQuery, IReadOnlyList<AccountDto>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.Handle(new GetMyAccountsQuery(), cancellationToken);

                return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.Problem(result);
            })
            .RequireUser()
            .WithName("GetMyAccounts")
            .WithTags("Accounts")
            .Produces<IReadOnlyList<AccountDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
