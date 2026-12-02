using Microsoft.EntityFrameworkCore;
using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Domain.Transfers;

namespace Wallet.Payments.Infrastructure.Persistence.Repositories;

internal sealed class TransferRepository(PaymentsDbContext context) : ITransferRepository
{
    public Task<Transfer?> GetByIdAsync(TransferId id, CancellationToken cancellationToken) =>
        context.Transfers.SingleOrDefaultAsync(transfer => transfer.Id == id, cancellationToken);

    public void Add(Transfer transfer) => context.Transfers.Add(transfer);
}
