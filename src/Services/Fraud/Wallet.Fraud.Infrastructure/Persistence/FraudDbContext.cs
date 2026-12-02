using Microsoft.EntityFrameworkCore;
using Wallet.Fraud.Application.Abstractions;
using Wallet.Fraud.Domain.Decisions;
using Wallet.Fraud.Infrastructure.Messaging;
using Wallet.Messaging.Inbox;
using Wallet.Messaging.Outbox;
using Wallet.SharedKernel;

namespace Wallet.Fraud.Infrastructure.Persistence;

/// <summary>The decision audit, outbox and inbox in the <c>FRAUD</c> schema. The counters live in Redis.</summary>
public sealed class FraudDbContext(DbContextOptions<FraudDbContext> options) : DbContext(options), IUnitOfWork
{
    public const string Schema = "FRAUD";

    public DbSet<FraudDecision> Decisions => Set<FraudDecision>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var aggregates = MoveDomainEventsToOutbox();
        var result = base.SaveChanges(acceptAllChangesOnSuccess);
        ClearDomainEvents(aggregates);
        return result;
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var aggregates = MoveDomainEventsToOutbox();
        var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        ClearDomainEvents(aggregates);
        return result;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FraudDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
    }

    // The outbox rows are added to this same SaveChanges, so they commit (or roll back) with the decision.
    private List<IHasDomainEvents> MoveDomainEventsToOutbox()
    {
        var aggregates = ChangeTracker.Entries<IHasDomainEvents>()
            .Select(entry => entry.Entity)
            .Where(aggregate => aggregate.DomainEvents.Count > 0)
            .ToList();

        var outboxMessages = aggregates
            .SelectMany(aggregate => aggregate.DomainEvents)
            .Select(FraudOutboxMapper.ToOutboxMessage)
            .OfType<OutboxMessage>();

        Set<OutboxMessage>().AddRange(outboxMessages);
        return aggregates;
    }

    // Cleared only after a successful save; a failed save leaves the events so nothing is silently lost.
    private static void ClearDomainEvents(List<IHasDomainEvents> aggregates) =>
        aggregates.ForEach(aggregate => aggregate.ClearDomainEvents());
}
