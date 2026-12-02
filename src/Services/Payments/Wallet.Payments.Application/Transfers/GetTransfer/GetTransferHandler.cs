using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel;
using Wallet.SharedKernel.Identity;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Payments.Application.Transfers.GetTransfer;

public sealed class GetTransferHandler(ICurrentUser currentUser, ITransferQueries queries)
    : IQueryHandler<GetTransferQuery, TransferDto>
{
    public async Task<Result<TransferDto>> Handle(GetTransferQuery query, CancellationToken cancellationToken)
    {
        var transfer = await queries.GetByIdForRequesterAsync(query.TransferId, currentUser.UserId, cancellationToken);

        // Someone else's transfer is reported as not found, so transfer ids cannot be probed.
        return transfer is null ? TransferErrors.NotFound : transfer;
    }
}
