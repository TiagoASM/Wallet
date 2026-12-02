using System.Reflection;
using NetArchTest.Rules;
using Wallet.Contracts;

namespace Wallet.ArchitectureTests;

public class ContractsTests
{
    private static readonly Assembly Contracts = typeof(IntegrationEvent).Assembly;

    [Fact]
    public void Contracts_DependOnNoOtherWalletProjectOrFramework()
    {
        var result = Types.InAssembly(Contracts)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Wallet.SharedKernel",
                "Wallet.Web",
                "Wallet.Ledger",
                "Wallet.Payments",
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "Confluent.Kafka")
            .GetResult();

        Assert.True(result.IsSuccessful, $"Contracts depend on: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void IntegrationEvents_AreSealedRecords()
    {
        var result = Types.InAssembly(Contracts)
            .That()
            .Inherit(typeof(IntegrationEvent))
            .Should()
            .BeSealed()
            .GetResult();

        Assert.True(result.IsSuccessful, $"Not sealed: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
