using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Wallet.Fraud.Domain.Decisions;
using Wallet.Fraud.Infrastructure;

namespace Wallet.Fraud.UnitTests;

public class FraudPolicyConfigurationTests
{
    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddFraudPolicy()
            .BuildServiceProvider();
    }

    [Fact]
    public void FraudSection_OverridesTheDefaults()
    {
        using var services = Build(new()
        {
            ["Fraud:HighAmountThreshold"] = "2000",
            ["Fraud:VelocityWindow"] = "00:05:00",
        });

        var policy = services.GetRequiredService<FraudPolicy>();

        Assert.Equal(2_000m, policy.HighAmountThreshold);
        Assert.Equal(TimeSpan.FromMinutes(5), policy.VelocityWindow);
        Assert.Equal(FraudPolicy.Default.DailyLimit, policy.DailyLimit);
    }

    [Fact]
    public void MissingSection_UsesTheDefaults()
    {
        using var services = Build([]);

        Assert.Equal(FraudPolicy.Default, services.GetRequiredService<FraudPolicy>());
    }

    [Fact]
    public void InvalidSection_IsRefused()
    {
        using var services = Build(new() { ["Fraud:ReviewScore"] = "90", ["Fraud:RejectScore"] = "80" });

        Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<FraudPolicy>());
    }
}
