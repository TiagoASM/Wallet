using System.Reflection;

namespace Wallet.ArchitectureTests;

// Layers are loaded by assembly name so that layers without any types yet are still covered.
public sealed record ServiceLayers(string Service)
{
    public static readonly string[] Services = ["Ledger", "Payments", "Fraud"];

    public string DomainNamespace => $"Wallet.{Service}.Domain";

    public string ApplicationNamespace => $"Wallet.{Service}.Application";

    public string InfrastructureNamespace => $"Wallet.{Service}.Infrastructure";

    public string ApiNamespace => $"Wallet.{Service}.Api";

    public Assembly Domain => Assembly.Load(DomainNamespace);

    public Assembly Application => Assembly.Load(ApplicationNamespace);

    public Assembly Infrastructure => Assembly.Load(InfrastructureNamespace);

    public Assembly Api => Assembly.Load(ApiNamespace);

    public static TheoryData<string> All() => new(Services);
}
