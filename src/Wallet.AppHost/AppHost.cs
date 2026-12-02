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

// Applies migrations and seeds required data, then exits. The APIs wait for it to finish successfully.
var migrations = builder.AddDotnetProject("migrations", "../Wallet.MigrationService/Wallet.MigrationService.csproj")
    .WithReference(walletDatabase)
    .WaitFor(walletDatabase);

// Event bus between services. Kafka UI (fixed port 8085) shows topics and messages while developing.
var kafka = builder.AddKafka("kafka", port: 9092)
    .WithLifetime(ContainerLifetime.Persistent)
    .WithDataVolume("wallet-kafka-data")
    .WithKafkaUI(kafkaUi => kafkaUi
        .WithHostPort(8085)
        .WithLifetime(ContainerLifetime.Persistent));

// Fraud counters (velocity, daily limit, known beneficiaries). Password is generated like Oracle's.
var redis = builder.AddRedis("redis", port: 6379)
    .WithLifetime(ContainerLifetime.Persistent)
    .WithDataVolume("wallet-redis-data");

// Ledger publishes its outbox to Kafka, so it gets the broker address and starts once Kafka is healthy.
var ledgerApi = builder.AddDotnetProject("ledger-api", "../Services/Ledger/Wallet.Ledger.Api/Wallet.Ledger.Api.csproj")
    .WithReference(walletDatabase)
    .WithReference(kafka)
    .WaitFor(kafka)
    .WaitForCompletion(migrations);

// Payments publishes transfers.requested through its outbox, like Ledger.
builder.AddDotnetProject("payments-api", "../Services/Payments/Wallet.Payments.Api/Wallet.Payments.Api.csproj")
    .WithReference(walletDatabase)
    .WithReference(kafka)
    .WaitFor(kafka)
    .WaitForCompletion(migrations);

// Fraud scores every requested transfer with counters in Redis and publishes fraud.decided through its outbox.
builder.AddDotnetProject("fraud-api", "../Services/Fraud/Wallet.Fraud.Api/Wallet.Fraud.Api.csproj")
    .WithReference(walletDatabase)
    .WithReference(kafka)
    .WithReference(redis)
    .WaitFor(kafka)
    .WaitFor(redis)
    .WaitForCompletion(migrations);

// ng serve does not read a PORT variable, so the dev server keeps its fixed port.
// The Angular dev server proxies /api/ledger to the Ledger API (proxy.conf.mjs); WithReference passes its address.
builder.AddJavaScriptApp("wallet-web", "../Web/wallet-web", "start")
    .WithReference(ledgerApi)
    .WithHttpEndpoint(port: 4200, isProxied: false)
    .WithExternalHttpEndpoints();

builder.Build().Run();
