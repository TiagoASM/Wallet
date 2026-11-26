using Microsoft.EntityFrameworkCore;
using Wallet.Ledger.Infrastructure.Persistence;

namespace Wallet.MigrationService;

/// <summary>
/// Applies pending migrations and seeds required data, then stops. The AppHost starts the APIs only after
/// this process exits successfully, so they never run against an out-of-date schema.
/// </summary>
internal sealed class Worker(
    IServiceProvider serviceProvider,
    IHostApplicationLifetime lifetime,
    TimeProvider timeProvider,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = serviceProvider.CreateAsyncScope();
            var ledger = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();

            await ledger.Database.MigrateAsync(stoppingToken);
            logger.LogInformation("Ledger migrations applied.");

            await LedgerSeed.EnsureSystemAccountsAsync(ledger, timeProvider.GetUtcNow(), stoppingToken);
            logger.LogInformation("Ledger system accounts ensured.");
        }
        catch (Exception exception)
        {
            // A non-zero exit code makes the AppHost keep the APIs from starting.
            logger.LogError(exception, "Database migration failed.");
            Environment.ExitCode = 1;
        }
        finally
        {
            lifetime.StopApplication();
        }
    }
}
