using Microsoft.EntityFrameworkCore;
using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;

namespace Wallet.Ledger.Infrastructure.Persistence;

// Domain events stay on the aggregates for now; the outbox (Wallet.Messaging) will turn them into messages on save.
public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options), IUnitOfWork
{
    public const string Schema = "LEDGER";

    internal const string AccountVersionProperty = "Version";

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<LedgerTransaction> Transactions => Set<LedgerTransaction>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        IncrementVersionOfChangedAccounts();

        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        IncrementVersionOfChangedAccounts();

        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // Application code must not depend on EF Core, so it gets its own exception type.
            throw new ConcurrencyConflictException(exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LedgerDbContext).Assembly);
    }

    // Holds live in their own table, so placing a hold would not touch the ACCOUNTS row on its own.
    // Bumping VERSION makes two concurrent operations on the same account conflict instead of both
    // passing the available-balance check.
    private void IncrementVersionOfChangedAccounts()
    {
        var changedAccounts = ChangeTracker.Entries<Account>()
            .Where(entry => entry.State == EntityState.Modified
                || entry.Entity.Holds.Any(hold => Entry(hold).State is EntityState.Added or EntityState.Modified));

        foreach (var account in changedAccounts.ToList())
        {
            var version = account.Property<long>(AccountVersionProperty);
            version.CurrentValue = version.OriginalValue + 1;
        }
    }
}
