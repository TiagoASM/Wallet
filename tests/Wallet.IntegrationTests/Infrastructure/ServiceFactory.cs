using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Wallet.IntegrationTests.Infrastructure;

/// <summary>
/// Runs one API in memory with its real Program.cs, pointed at the test containers. Development environment, so the
/// dev-only deposit endpoint exists, as in <c>aspire run</c>.
/// </summary>
internal sealed class ServiceFactory<TProgram>(IReadOnlyDictionary<string, string> settings)
    : WebApplicationFactory<TProgram>
    where TProgram : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // UseSetting values are visible while Program.cs builds, which is when it reads its connection strings.
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }
    }
}
