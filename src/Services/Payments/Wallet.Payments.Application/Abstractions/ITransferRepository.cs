using Wallet.Payments.Domain.Transfers;

namespace Wallet.Payments.Application.Abstractions;

public interface ITransferRepository
{
    Task<Transfer?> GetByIdAsync(TransferId id, CancellationToken cancellationToken);

    void Add(Transfer transfer);
}
