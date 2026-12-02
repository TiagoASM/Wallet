using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Wallet.Fraud.Infrastructure.Persistence;

/// <summary>
/// Lets dotnet-ef create the context without starting the API. Generating a migration never connects,
/// so a placeholder is enough; commands that do connect (database update) take --connection.
/// </summary>
internal sealed class FraudDesignTimeDbContextFactory : IDesignTimeDbContextFactory<FraudDbContext>
{
    private const string PlaceholderConnectionString = "User Id=design-time;Password=unused;Data Source=localhost:1521/FREEPDB1";

    public FraudDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<FraudDbContext>();
        FraudDbContextOptions.Configure(options, PlaceholderConnectionString);
        return new FraudDbContext(options.Options);
    }
}
