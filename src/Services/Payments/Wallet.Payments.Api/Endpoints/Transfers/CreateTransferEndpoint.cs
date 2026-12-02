using Microsoft.AspNetCore.Mvc;
using Wallet.Payments.Application.Transfers.CreateTransfer;
using Wallet.SharedKernel.Messaging;
using Wallet.Web;
using Wallet.Web.Idempotency;
using Wallet.Web.Identity;

namespace Wallet.Payments.Api.Endpoints.Transfers;

internal sealed class CreateTransferEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/transfers", async (
                CreateTransferRequest request,
                // Checked by IdempotencyMiddleware; declared here so OpenAPI (and the Angular client) require it.
                [FromHeader(Name = IdempotencyMiddleware.HeaderName)] string idempotencyKey,
                ICommandHandler<CreateTransferCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.Handle(
                    new CreateTransferCommand(request.SourceAccountId, request.DestinationAccountId, request.Amount, request.Currency),
                    cancellationToken);

                // 202: the transfer is accepted, not done. The saga continues in the background; poll GetTransfer.
                return result.IsSuccess
                    ? Results.AcceptedAtRoute("GetTransfer", new { transferId = result.Value }, new CreateTransferResponse(result.Value))
                    : ApiResults.Problem(result);
            })
            .RequireUser()
            .RequireIdempotencyKey()
            .WithName("CreateTransfer")
            .WithTags("Transfers")
            .Produces<CreateTransferResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    public sealed record CreateTransferRequest(Guid SourceAccountId, Guid DestinationAccountId, decimal Amount, string? Currency);

    public sealed record CreateTransferResponse(Guid Id);
}
