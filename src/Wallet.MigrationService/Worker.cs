using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using Wallet.Ledger.Infrastructure.Persistence;
using Wallet.Payments.Infrastructure.Persistence;
using Wallet.Fraud.Infrastructure.Persistence;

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
    // Oracle reports healthy once the server answers, but FREEPDB1 can still be opening for a while after that.
    private const int MaxAttempts = 30;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    // Errors that only mean "Oracle is still starting": worth waiting for. Anything else fails at once.
    private static readonly HashSet<int> StartupErrorNumbers =
    [
        1033,  // ORA-01033: initialization or shutdown in progress
        1109,  // ORA-01109: database not open
        12514, // ORA-12514: listener does not know of the service yet
        12528, // ORA-12528: listener is blocking new connections
    ];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await MigrateWhenDatabaseIsOpenAsync(stoppingToken);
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

    private async Task MigrateWhenDatabaseIsOpenAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await MigrateAndSeedAsync(stoppingToken);
                return;
            }
            catch (OracleException exception) when (StartupErrorNumbers.Contains(exception.Number) && attempt < MaxAttempts)
            {
                logger.LogWarning(
                    "Oracle is still starting (ORA-{ErrorNumber:00000}), attempt {Attempt}/{MaxAttempts}. Retrying in {Delay}.",
                    exception.Number, attempt, MaxAttempts, RetryDelay);
                await Task.Delay(RetryDelay, timeProvider, stoppingToken);
            }
        }
    }

    private async Task MigrateAndSeedAsync(CancellationToken stoppingToken)
    {
        // A fresh scope per attempt, so a failed connection is never reused.
        await using var scope = serviceProvider.CreateAsyncScope();
        var ledger = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();

        await ledger.Database.MigrateAsync(stoppingToken);
        logger.LogInformation("Ledger migrations applied.");

        await LedgerSeed.EnsureSystemAccountsAsync(ledger, timeProvider.GetUtcNow(), stoppingToken);
        logger.LogInformation("Ledger system accounts ensured.");

        var accountsPublished = await LedgerSeed.PublishMissingAccountOpenedAsync(ledger, stoppingToken);
        logger.LogInformation("Ledger accounts published to Fraud for the first time: {Count}.", accountsPublished);

        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        await payments.Database.MigrateAsync(stoppingToken);
        logger.LogInformation("Payments migrations applied.");

        var fraud = scope.ServiceProvider.GetRequiredService<FraudDbContext>();
        await fraud.Database.MigrateAsync(stoppingToken);
        logger.LogInformation("Fraud migrations applied.");
    }
}
