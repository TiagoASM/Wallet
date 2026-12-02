using Wallet.MigrationService;
using LedgerInfrastructure = Wallet.Ledger.Infrastructure.DependencyInjection;
using PaymentsInfrastructure = Wallet.Payments.Infrastructure.DependencyInjection;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

var connectionString = builder.Configuration.GetConnectionString("wallet-db")
    ?? throw new InvalidOperationException("Connection string 'wallet-db' is missing.");

builder.Services.AddSingleton(TimeProvider.System);

// Both services name their extension AddInfrastructure, so they are called through their classes.
LedgerInfrastructure.AddInfrastructure(builder.Services, connectionString);
PaymentsInfrastructure.AddInfrastructure(builder.Services, connectionString);

builder.Services.AddHostedService<Worker>();

builder.Build().Run();
