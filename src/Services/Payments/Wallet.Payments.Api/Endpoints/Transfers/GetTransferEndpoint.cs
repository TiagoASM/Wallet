using Wallet.Payments.Application.Transfers;
using Wallet.Payments.Application.Transfers.GetTransfer;
using Wallet.SharedKernel.Messaging;
using Wallet.Web;
using Wallet.Web.Identity;

namespace Wallet.Payments.Api.Endpoints.Transfers;

internal sealed class GetTransferEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/transfers/{transferId:guid}", async (
                Guid transferId,
                IQueryHandler<GetTransferQuery, TransferDto> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.Handle(new GetTransferQuery(transferId), cancellationToken);

                return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.Problem(result);
            })
            .RequireUser()
            .WithName("GetTransfer")
            .WithTags("Transfers")
            .Produces<TransferDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
