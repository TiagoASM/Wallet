using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Wallet.Web.Idempotency;

/// <summary>
/// Stores idempotency records with <typeparamref name="TDbContext"/>. Each call uses its own DbContext (new scope),
/// so saving a record can never also save half-finished changes the endpoint left in the request's DbContext.
/// </summary>
internal sealed class EfIdempotencyStore<TDbContext>(IServiceScopeFactory scopeFactory) : IIdempotencyStore
    where TDbContext : DbContext
{
    public async Task<IdempotencyRecord?> TryStartAsync(
        string userId, string key, string requestHash, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var existing = await FindAsync(userId, key, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
            dbContext.Add(IdempotencyRecord.Start(userId, key, requestHash, now));
            await dbContext.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException)
        {
            // Another request with the same key inserted first (primary key violation): that one wins.
            return await FindAsync(userId, key, cancellationToken) ?? throw new InvalidOperationException(
                $"Could not store idempotency key '{key}' and no existing record was found.");
        }
    }

    public async Task CompleteAsync(
        string userId, string key, int statusCode, string? contentType, string responseBody, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

        var record = await dbContext.Set<IdempotencyRecord>()
            .SingleAsync(record => record.UserId == userId && record.Key == key, cancellationToken);
        record.Complete(statusCode, contentType, responseBody, now);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ReleaseAsync(string userId, string key, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

        await dbContext.Set<IdempotencyRecord>()
            .Where(record => record.UserId == userId && record.Key == key)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<IdempotencyRecord?> FindAsync(string userId, string key, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

        return await dbContext.Set<IdempotencyRecord>()
            .AsNoTracking()
            .SingleOrDefaultAsync(record => record.UserId == userId && record.Key == key, cancellationToken);
    }
}
