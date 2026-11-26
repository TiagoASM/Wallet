using NetArchTest.Rules;
using TestResult = NetArchTest.Rules.TestResult;

namespace Wallet.ArchitectureTests;

public class LayerDependencyTests
{
    private static readonly string[] Frameworks =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Oracle",
        "Confluent.Kafka",
        "StackExchange.Redis",
        "Wallet.Web",
    ];

    [Theory]
    [MemberData(nameof(ServiceLayers.All), MemberType = typeof(ServiceLayers))]
    public void Domain_DependsOnlyOnSharedKernel(string service)
    {
        var layers = new ServiceLayers(service);

        var result = Types.InAssembly(layers.Domain)
            .ShouldNot()
            .HaveDependencyOnAny([layers.ApplicationNamespace, layers.InfrastructureNamespace, layers.ApiNamespace, .. Frameworks])
            .GetResult();

        AssertSuccessful(result);
    }

    [Theory]
    [MemberData(nameof(ServiceLayers.All), MemberType = typeof(ServiceLayers))]
    public void Application_DoesNotDependOnInfrastructureOrApi(string service)
    {
        var layers = new ServiceLayers(service);

        var result = Types.InAssembly(layers.Application)
            .ShouldNot()
            .HaveDependencyOnAny([layers.InfrastructureNamespace, layers.ApiNamespace, .. Frameworks])
            .GetResult();

        AssertSuccessful(result);
    }

    [Theory]
    [MemberData(nameof(ServiceLayers.All), MemberType = typeof(ServiceLayers))]
    public void Infrastructure_DoesNotDependOnApi(string service)
    {
        var layers = new ServiceLayers(service);

        var result = Types.InAssembly(layers.Infrastructure)
            .ShouldNot()
            .HaveDependencyOn(layers.ApiNamespace)
            .GetResult();

        AssertSuccessful(result);
    }

    [Theory]
    [MemberData(nameof(ServiceLayers.All), MemberType = typeof(ServiceLayers))]
    public void Service_DoesNotDependOnOtherServices(string service)
    {
        var layers = new ServiceLayers(service);
        var otherServices = ServiceLayers.Services
            .Where(other => other != service)
            .Select(other => $"Wallet.{other}.")
            .ToArray();

        foreach (var assembly in new[] { layers.Domain, layers.Application, layers.Infrastructure, layers.Api })
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOnAny(otherServices)
                .GetResult();

            AssertSuccessful(result);
        }
    }

    private static void AssertSuccessful(TestResult result)
    {
        var offenders = string.Join(", ", result.FailingTypeNames ?? []);
        Assert.True(result.IsSuccessful, $"Layering rule broken by: {offenders}");
    }
}
