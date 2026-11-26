using Microsoft.EntityFrameworkCore;
using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Infrastructure.Persistence;

/// <summary>Internal accounts the ledger cannot work without. Safe to run on every start.</summary>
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
}
