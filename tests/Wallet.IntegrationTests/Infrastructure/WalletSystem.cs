extern alias FraudApi;
extern alias LedgerApi;
extern alias PaymentsApi;

using System.Reflection;
using System.Text.Json;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Contracts;
using Wallet.Fraud.Infrastructure.Persistence;
using Wallet.Ledger.Infrastructure.Persistence;
using Wallet.Payments.Infrastructure.Persistence;
using FraudInfrastructure = Wallet.Fraud.Infrastructure.DependencyInjection;
using LedgerInfrastructure = Wallet.Ledger.Infrastructure.DependencyInjection;
using PaymentsInfrastructure = Wallet.Payments.Infrastructure.DependencyInjection;

namespace Wallet.IntegrationTests.Infrastructure;

/// <summary>
/// The whole wallet back end for the tests: containers, schemas and migrations (what Wallet.MigrationService does),
/// Kafka topics, then the Ledger, Payments and Fraud APIs with their outbox publishers and Kafka consumers running.
/// Started once and shared by every test of a class; each test uses its own users so they never interfere.
/// </summary>
public sealed class WalletSystem : IAsyncLifetime
{
    private readonly WalletContainers _containers = new();
    private ServiceFactory<LedgerApi::Program>? _ledger;
    private ServiceFactory<PaymentsApi::Program>? _payments;
    private ServiceFactory<FraudApi::Program>? _fraud;

    public HttpClient Ledger { get; private set; } = null!;

    public HttpClient Payments { get; private set; } = null!;

    /// <summary>Fraud's services, to check what Fraud knows (it has no HTTP endpoints yet).</summary>
    public IServiceProvider FraudServices => _fraud!.Services;

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await _containers.StartAsync(cancellationToken);
        await MigrateAndSeedAsync(cancellationToken);
        await CreateTopicsAsync(cancellationToken);

        var settings = new Dictionary<string, string>
        {
            ["ConnectionStrings:wallet-db"] = _containers.OracleConnectionString,
            ["ConnectionStrings:kafka"] = _containers.KafkaBootstrapServers,
            ["ConnectionStrings:redis"] = _containers.RedisConnectionString,
        };

        _ledger = new ServiceFactory<LedgerApi::Program>(settings);
        _payments = new ServiceFactory<PaymentsApi::Program>(settings);
        _fraud = new ServiceFactory<FraudApi::Program>(settings);

        // Creating a client (or reading Services) starts the host, and with it the outbox and Kafka workers.
        Ledger = _ledger.CreateClient();
        Payments = _payments.CreateClient();
        _ = _fraud.Services;
    }

    public async ValueTask DisposeAsync()
    {
        Ledger?.Dispose();
        Payments?.Dispose();

        if (_ledger is not null) await _ledger.DisposeAsync();
        if (_payments is not null) await _payments.DisposeAsync();
        if (_fraud is not null) await _fraud.DisposeAsync();

        await _containers.DisposeAsync();
    }

    /// <summary>
    /// Reads a topic from the start, as a brand-new consumer group (it never steals messages from the services), until
    /// the event of this transfer shows up. Returns its JSON.
    /// </summary>
    public async Task<JsonElement> WaitForTransferEventAsync(string topic, Guid transferId)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _containers.KafkaBootstrapServers,
            GroupId = $"test-{Guid.NewGuid():N}",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(topic);

        try
        {
            var deadline = DateTimeOffset.UtcNow.AddSeconds(60);
            while (DateTimeOffset.UtcNow < deadline)
            {
                // Consume blocks, so it runs on the thread pool to keep the test runner responsive.
                var result = await Task.Run(() => consumer.Consume(TimeSpan.FromSeconds(1)), TestContext.Current.CancellationToken);
                if (result?.Message is null)
                {
                    continue;
                }

                using var document = JsonDocument.Parse(result.Message.Value);
                if (document.RootElement.GetProperty("transferId").GetGuid() == transferId)
                {
                    return document.RootElement.Clone();
                }
            }
        }
        finally
        {
            consumer.Close();
        }

        throw new TimeoutException($"No event for transfer {transferId} on {topic} within 60 seconds.");
    }

    private async Task MigrateAndSeedAsync(CancellationToken cancellationToken)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        LedgerInfrastructure.AddInfrastructure(services, _containers.OracleConnectionString);
        PaymentsInfrastructure.AddInfrastructure(services, _containers.OracleConnectionString);
        FraudInfrastructure.AddInfrastructure(services, _containers.OracleConnectionString);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var ledger = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
        await ledger.Database.MigrateAsync(cancellationToken);
        await LedgerSeed.EnsureSystemAccountsAsync(ledger, TimeProvider.System.GetUtcNow(), cancellationToken);

        await scope.ServiceProvider.GetRequiredService<PaymentsDbContext>().Database.MigrateAsync(cancellationToken);
        await scope.ServiceProvider.GetRequiredService<FraudDbContext>().Database.MigrateAsync(cancellationToken);
    }

    /// <summary>
    /// The broker creates topics on first use, but a consumer subscribed to a topic that does not exist yet only
    /// notices it at the next metadata refresh (minutes). Creating them up front keeps the test fast.
    /// </summary>
    private async Task CreateTopicsAsync(CancellationToken cancellationToken)
    {
        var topics = typeof(Topics)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Select(name => new TopicSpecification { Name = name, NumPartitions = 1, ReplicationFactor = 1 })
            .ToList();

        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = _containers.KafkaBootstrapServers })
            .Build();

        // The port opens a moment before the broker accepts requests.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await admin.CreateTopicsAsync(topics);
                return;
            }
            catch (CreateTopicsException exception) when (exception.Results.All(result =>
                result.Error.Code is ErrorCode.NoError or ErrorCode.TopicAlreadyExists))
            {
                return; // an earlier attempt created them before failing
            }
            catch (KafkaException) when (attempt < 30)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }
    }
}
