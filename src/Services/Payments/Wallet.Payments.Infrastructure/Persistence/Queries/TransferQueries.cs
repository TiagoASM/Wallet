using Microsoft.EntityFrameworkCore;
using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Application.Transfers;
using Wallet.Payments.Domain.Transfers;

namespace Wallet.Payments.Infrastructure.Persistence.Queries;

internal sealed class TransferQueries(PaymentsDbContext context) : ITransferQueries
{
    public async Task<TransferDto?> GetByIdForRequesterAsync(
        Guid transferId, string requestedBy, CancellationToken cancellationToken)
    {
        var id = new TransferId(transferId);

        var row = await context.Transfers.AsNoTracking()
            .Where(transfer => transfer.Id == id && transfer.RequestedBy == requestedBy)
            .Select(transfer => new
            {
                transfer.Id,
                transfer.SourceAccountId,
                transfer.DestinationAccountId,
                Amount = transfer.Amount.Amount,
                transfer.Amount.Currency,
                transfer.Status,
                transfer.FailureReason,
                transfer.FailureDescription,
                transfer.FraudOutcome,
                transfer.FraudScore,
                transfer.CreatedAt,
                transfer.UpdatedAt,
            })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new TransferDto(
                row.Id.Value,
                row.SourceAccountId,
                row.DestinationAccountId,
                row.Amount,
                row.Currency.Code,
                row.Status.ToString(),
                row.FailureReason,
                row.FailureDescription,
                row.FraudOutcome?.ToString(),
                row.FraudScore,
                row.CreatedAt,
                row.UpdatedAt);
    }
}
