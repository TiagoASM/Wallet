using System.Net;
using System.Net.Sockets;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Oracle.ManagedDataAccess.Client;

namespace Wallet.IntegrationTests.Infrastructure;

/// <summary>
/// Oracle, Kafka and Redis containers built from the same images as <c>aspire run</c> (already on the machine, so
/// nothing large is downloaded). Random host ports, no volumes: they never touch the dev containers. Kafka and Redis
/// are thrown away after each run; Oracle is reused (see below).
/// </summary>
internal sealed class WalletContainers : IAsyncDisposable
{
    // Test-only database, removed with its container, so a fixed password is fine here.
    private const string OraclePassword = "WalletTest_1";

    private readonly IContainer _oracle;
    private readonly IContainer _kafka;
    private readonly IContainer _redis;
    private readonly int _kafkaHostPort = FreeTcpPort();

    public WalletContainers()
    {
        // A fresh Oracle takes about five minutes to boot, so this one container is kept running and reused by the
        // next runs (remove it in Docker Desktop to start clean). Tests create their own users, so old data is harmless.
        _oracle = new ContainerBuilder("container-registry.oracle.com/database/free:23.26.3.0")
            .WithReuse(true)
            .WithLabel("wallet.purpose", "integration-tests")
            .WithEnvironment("ORACLE_PWD", OraclePassword)
            .WithPortBinding(1521, assignRandomHostPort: true)
            .WithResourceMapping(FilePath.Of(Path.Combine(AppContext.BaseDirectory, "db", "01_schemas.sql")), DirectoryPath.Of("/opt/oracle/scripts/startup/"))
            // Only "the port answers": the real readiness check is WaitForOracleSchemasAsync.
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(1521))
            .Build();

        // Same listeners as Aspire's Kafka resource. Clients must be told the host port, so it is chosen up front.
        _kafka = new ContainerBuilder("confluentinc/confluent-local:8.4.0")
            .WithPortBinding(_kafkaHostPort, 9092)
            .WithEnvironment("KAFKA_LISTENERS",
                "PLAINTEXT://localhost:29092,CONTROLLER://localhost:29093,PLAINTEXT_HOST://0.0.0.0:9092,PLAINTEXT_INTERNAL://0.0.0.0:9093")
            .WithEnvironment("KAFKA_LISTENER_SECURITY_PROTOCOL_MAP",
                "CONTROLLER:PLAINTEXT,PLAINTEXT:PLAINTEXT,PLAINTEXT_HOST:PLAINTEXT,PLAINTEXT_INTERNAL:PLAINTEXT")
            .WithEnvironment("KAFKA_ADVERTISED_LISTENERS",
                $"PLAINTEXT://localhost:29092,PLAINTEXT_HOST://localhost:{_kafkaHostPort},PLAINTEXT_INTERNAL://kafka:9093")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(9092))
            .Build();

        _redis = new ContainerBuilder("redis:8.10")
            .WithPortBinding(6379, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Ready to accept connections"))
            .Build();
    }

    public string OracleConnectionString =>
        $"User Id=system;Password={OraclePassword};Data Source=127.0.0.1:{_oracle.GetMappedPublicPort(1521)}/FREEPDB1";

    public string KafkaBootstrapServers => $"localhost:{_kafkaHostPort}";

    public string RedisConnectionString => $"127.0.0.1:{_redis.GetMappedPublicPort(6379)}";

    /// <summary>Starts all three in parallel and returns once Oracle has its schemas (minutes on a fresh container).</summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await Task.WhenAll(
            _oracle.StartAsync(cancellationToken),
            _kafka.StartAsync(cancellationToken),
            _redis.StartAsync(cancellationToken));

        await WaitForOracleSchemasAsync(cancellationToken);
    }

    /// <summary>Oracle is left running on purpose, so the next run reuses it.</summary>
    public async ValueTask DisposeAsync()
    {
        await _kafka.DisposeAsync();
        await _redis.DisposeAsync();
    }

    /// <summary>
    /// The wait strategy reads the log, but a restarted reused container still shows the previous boot's lines, so the
    /// real check is logging in to FREEPDB1 and finding the schemas the startup script creates.
    /// </summary>
    private async Task WaitForOracleSchemasAsync(CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow.AddMinutes(10);

        while (true)
        {
            try
            {
                await using var connection = new OracleConnection(OracleConnectionString);
                await connection.OpenAsync(cancellationToken);

                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM ALL_USERS WHERE USERNAME IN ('LEDGER', 'PAYMENTS', 'FRAUD')";
                if (Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) == 3)
                {
                    return;
                }
            }
            catch (OracleException) when (DateTimeOffset.UtcNow < deadline)
            {
                // Still booting: listener up but FREEPDB1 not open yet, or the startup script not run yet.
            }

            if (DateTimeOffset.UtcNow >= deadline)
            {
                throw new TimeoutException("Oracle did not become ready with its schemas within 10 minutes.");
            }

            await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
        }
    }

    private static int FreeTcpPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
