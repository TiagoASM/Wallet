using Microsoft.EntityFrameworkCore;
using Wallet.Ledger.Domain.Accounts;
using Wallet.Ledger.Infrastructure.Messaging;
using Wallet.Messaging;
using Wallet.Messaging.Outbox;
using Wallet.SharedKernel;
using IntegrationEvents = Wallet.Contracts.Ledger;

namespace Wallet.Ledger.Infrastructure.Persistence;

/// <summary>Data the ledger cannot work without. Safe to run on every start.</summary>
public static class LedgerSeed
{
    public static async Task EnsureSystemAccountsAsync(LedgerDbContext context, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var clearingExists = await context.Accounts
            .AnyAsync(account => account.Type == AccountType.Clearing, cancellationToken);

        if (clearingExists)
        {
            return;
        }

        var clearing = Account.Open(AccountType.Clearing, ownerId: null, Currency.Eur, now).Value;
        context.Accounts.Add(clearing);

        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Writes an AccountOpened outbox row for every user account that never had one: accounts opened before the event
    /// existed. Accounts opened since then get theirs in the same save that creates them, so they are never repeated.
    /// </summary>
    /// <returns>How many accounts were published now.</returns>
    public static async Task<int> PublishMissingAccountOpenedAsync(LedgerDbContext context, CancellationToken cancellationToken)
    {
        var accountOpenedType = EventSerializer.TypeName(typeof(IntegrationEvents.AccountOpened));
        var published = (await context.Set<OutboxMessage>()
                .Where(message => message.Type == accountOpenedType)
                .Select(message => message.Key)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var accounts = await context.Accounts.AsNoTracking()
            .Where(account => account.OwnerId != null)
            .Select(account => new { account.Id, account.OwnerId, account.Type, account.Currency, account.OpenedAt })
            .ToListAsync(cancellationToken);

        var missing = accounts
            .Where(account => !published.Contains(account.Id.Value.ToString()))
            .Select(account => LedgerOutboxMapper.AccountOpenedMessage(
                account.Id, account.OwnerId!, account.Type, account.Currency, account.OpenedAt))
            .ToList();

        if (missing.Count == 0)
        {
            return 0;
        }

        context.Set<OutboxMessage>().AddRange(missing);
        await context.SaveChangesAsync(cancellationToken);
        return missing.Count;
    }
}
