var builder = DistributedApplication.CreateBuilder(args);

// Generated on the first run and saved by the Aspire CLI in %USERPROFILE%\.aspire\secrets\<UserSecretsId>\Development.json,
// so the same password is reused on every run.
var oraclePassword = builder.AddParameter("oracle-password", secret: true);

// Persistent lifetime: Oracle takes minutes to boot, so the container survives between `aspire run` sessions.
var oracle = builder.AddOracle("oracle", oraclePassword, port: 1521)
    .WithLifetime(ContainerLifetime.Persistent)
    .WithDataVolume("wallet-oracle-data")
    // Copied into /opt/oracle/scripts, so db/startup/*.sql runs on every container start.
    .WithInitFiles("../../db");

var walletDatabase = oracle.AddDatabase("wallet-db", "FREEPDB1");

builder.AddDotnetProject("ledger-api", "../Services/Ledger/Wallet.Ledger.Api/Wallet.Ledger.Api.csproj")
    .WithReference(walletDatabase)
    .WaitFor(walletDatabase);

builder.AddDotnetProject("payments-api", "../Services/Payments/Wallet.Payments.Api/Wallet.Payments.Api.csproj")
    .WithReference(walletDatabase)
    .WaitFor(walletDatabase);

// ng serve does not read a PORT variable, so the dev server keeps its fixed port.
builder.AddJavaScriptApp("wallet-web", "../Web/wallet-web", "start")
    .WithHttpEndpoint(port: 4200, isProxied: false)
    .WithExternalHttpEndpoints();

builder.Build().Run();
