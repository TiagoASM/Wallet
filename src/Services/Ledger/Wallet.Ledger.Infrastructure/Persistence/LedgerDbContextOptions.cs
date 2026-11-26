using Microsoft.EntityFrameworkCore;

namespace Wallet.Ledger.Infrastructure.Persistence;

/// <summary>Oracle settings shared by the running service and the dotnet-ef design-time tooling.</summary>
internal static class LedgerDbContextOptions
{
    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseOracle(
            connectionString,
            oracle => oracle.MigrationsHistoryTable("__EF_MIGRATIONS_HISTORY", LedgerDbContext.Schema));
}
