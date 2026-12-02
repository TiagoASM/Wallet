namespace Wallet.Payments.Application.Abstractions;

/// <summary>Saves every change made during the use case in one database transaction.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
