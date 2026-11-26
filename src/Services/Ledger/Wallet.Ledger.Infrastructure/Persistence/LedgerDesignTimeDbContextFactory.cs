using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Wallet.Ledger.Infrastructure.Persistence;

/// <summary>
/// Lets dotnet-ef create the context without starting the API. Generating a migration never connects,
/// so a placeholder is enough; commands that do connect (database update) take --connection.
/// </summary>
internal sealed class LedgerDesignTimeDbContextFactory : IDesignTimeDbContextFactory<LedgerDbContext>
{
    private const string PlaceholderConnectionString = "User Id=design-time;Password=unused;Data Source=localhost:1521/FREEPDB1";

    public LedgerDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<LedgerDbContext>();
        LedgerDbContextOptions.Configure(options, PlaceholderConnectionString);
        return new LedgerDbContext(options.Options);
    }
}
