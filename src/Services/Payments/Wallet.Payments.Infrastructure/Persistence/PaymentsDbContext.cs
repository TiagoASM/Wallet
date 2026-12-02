using Microsoft.EntityFrameworkCore;
using Wallet.Messaging.Inbox;
using Wallet.Messaging.Outbox;
using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Domain.Transfers;
using Wallet.Payments.Infrastructure.Messaging;
using Wallet.SharedKernel;
using Wallet.Web.Idempotency;

namespace Wallet.Payments.Infrastructure.Persistence;

public sealed class PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : DbContext(options), IUnitOfWork
{
    public const string Schema = "PAYMENTS";

    public DbSet<Transfer> Transfers => Set<Transfer>();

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
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentsDbContext).Assembly);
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
            .Select(PaymentsOutboxMapper.ToOutboxMessage)
            .OfType<OutboxMessage>();

        Set<OutboxMessage>().AddRange(outboxMessages);
        return aggregates;
    }

    // Cleared only after a successful save; a failed save leaves the events so nothing is silently lost.
    private static void ClearDomainEvents(List<IHasDomainEvents> aggregates) =>
        aggregates.ForEach(aggregate => aggregate.ClearDomainEvents());
}
