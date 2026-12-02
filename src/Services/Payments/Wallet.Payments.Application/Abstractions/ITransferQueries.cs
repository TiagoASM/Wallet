using Wallet.Payments.Application.Transfers;

namespace Wallet.Payments.Application.Abstractions;

/// <summary>Read-only projections straight from the database (no aggregates loaded).</summary>
public interface ITransferQueries
{
    /// <summary>Returns null when the transfer does not exist or was requested by someone else.</summary>
    Task<TransferDto?> GetByIdForRequesterAsync(Guid transferId, string requestedBy, CancellationToken cancellationToken);
}
