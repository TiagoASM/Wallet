using Wallet.Ledger.Application.Accounts;
using Wallet.Ledger.Application.Accounts.GetAccount;
using Wallet.SharedKernel.Messaging;
using Wallet.Web;
using Wallet.Web.Identity;

namespace Wallet.Ledger.Api.Endpoints.Accounts;

internal sealed class GetAccountEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/accounts/{accountId:guid}", async (
                Guid accountId,
                IQueryHandler<GetAccountQuery, AccountDto> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.Handle(new GetAccountQuery(accountId), cancellationToken);

                return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.Problem(result);
            })
            .RequireUser()
            .WithName("GetAccount")
            .WithTags("Accounts")
            .Produces<AccountDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
