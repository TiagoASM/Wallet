using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Application.Transfers;
using Wallet.Payments.Domain.Transfers;
using Wallet.SharedKernel.Identity;

namespace Wallet.Payments.UnitTests.Application;

internal sealed class FakeCurrentUser(string userId) : ICurrentUser
{
    public string UserId { get; } = userId;
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class InMemoryTransferRepository : ITransferRepository
{
    public List<Transfer> Added { get; } = [];

    public Task<Transfer?> GetByIdAsync(TransferId id, CancellationToken cancellationToken) =>
        Task.FromResult(Added.SingleOrDefault(transfer => transfer.Id == id));

    public void Add(Transfer transfer) => Added.Add(transfer);
}

internal sealed class FakeTransferQueries : ITransferQueries
{
    public List<(string RequestedBy, TransferDto Transfer)> Rows { get; } = [];

    public Task<TransferDto?> GetByIdForRequesterAsync(Guid transferId, string requestedBy, CancellationToken cancellationToken) =>
        Task.FromResult(Rows
            .Where(row => row.RequestedBy == requestedBy && row.Transfer.Id == transferId)
            .Select(row => row.Transfer)
            .SingleOrDefault());
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}
