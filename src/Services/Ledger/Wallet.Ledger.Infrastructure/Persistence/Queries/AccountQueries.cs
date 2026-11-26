using Microsoft.EntityFrameworkCore;
using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Application.Accounts;
using Wallet.Ledger.Domain.Accounts;

namespace Wallet.Ledger.Infrastructure.Persistence.Queries;

internal sealed class AccountQueries(LedgerDbContext context) : IAccountQueries
{
    public async Task<IReadOnlyList<AccountDto>> GetByOwnerAsync(string ownerId, CancellationToken cancellationToken) =>
        await Project(context.Accounts.AsNoTracking()
                .Where(account => account.OwnerId == ownerId)
                .OrderBy(account => account.OpenedAt))
            .ToListAsync(cancellationToken);

    public async Task<AccountDto?> GetByIdForOwnerAsync(Guid accountId, string ownerId, CancellationToken cancellationToken)
    {
        var id = new AccountId(accountId);

        return await Project(context.Accounts.AsNoTracking().Where(account => account.Id == id && account.OwnerId == ownerId))
            .SingleOrDefaultAsync(cancellationToken);
    }

    // Held and available amounts are computed by the database in the same query.
    private static IQueryable<AccountDto> Project(IQueryable<Account> accounts) =>
        accounts.Select(account => new
            {
                account.Id,
                account.Type,
                account.Currency,
                Balance = account.Balance.Amount,
                Held = account.Holds.Where(hold => hold.Status == HoldStatus.Active).Sum(hold => hold.Amount.Amount),
                account.OpenedAt,
            })
            .Select(row => new AccountDto(
                row.Id.Value,
                row.Type.ToString(),
                row.Currency.Code,
                row.Balance,
                row.Held,
                row.Balance - row.Held,
                row.OpenedAt));
}
