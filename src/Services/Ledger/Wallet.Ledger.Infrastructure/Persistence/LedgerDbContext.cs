using Microsoft.EntityFrameworkCore;
using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Domain.Transactions;
using Wallet.Ledger.Infrastructure.Messaging;
using Wallet.Messaging.Inbox;
using Wallet.Messaging.Outbox;
using Wallet.SharedKernel;
using Wallet.Web.Idempotency;

namespace Wallet.Ledger.Infrastructure.Persistence;

public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options), IUnitOfWork
{
    public const string Schema = "LEDGER";

    internal const string AccountVersionProperty = "Version";

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<LedgerTransaction> Transactions => Set<LedgerTransaction>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        IncrementVersionOfChangedAccounts();
        var aggregates = MoveDomainEventsToOutbox();

        try
        {
            var result = base.SaveChanges(acceptAllChangesOnSuccess);
            ClearDomainEvents(aggregates);
            return result;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        IncrementVersionOfChangedAccounts();
        var aggregates = MoveDomainEventsToOutbox();

        try
        {
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            ClearDomainEvents(aggregates);
            return result;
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
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new IdempotencyRecordConfiguration());
    }

    // The outbox rows are added to this same SaveChanges, so they commit (or roll back) with the business change.
    private List<IHasDomainEvents> MoveDomainEventsToOutbox()
    {
        var aggregates = ChangeTracker.Entries<IHasDomainEvents>()
            .Select(entry => entry.Entity)
            .Where(aggregate => aggregate.DomainEvents.Count > 0)
            .ToList();

        var outboxMessages = aggregates
            .SelectMany(aggregate => aggregate.DomainEvents)
            .Select(LedgerOutboxMapper.ToOutboxMessage)
            .OfType<OutboxMessage>();

        Set<OutboxMessage>().AddRange(outboxMessages);
        return aggregates;
    }

    // Cleared only after a successful save; a failed save leaves the events so nothing is silently lost.
    private static void ClearDomainEvents(List<IHasDomainEvents> aggregates) =>
        aggregates.ForEach(aggregate => aggregate.ClearDomainEvents());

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
