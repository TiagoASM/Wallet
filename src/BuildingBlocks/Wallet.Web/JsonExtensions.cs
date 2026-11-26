using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;

namespace Wallet.Web;

public static class JsonExtensions
{
    /// <summary>
    /// HTTP JSON conventions shared by every API. Numbers must be JSON numbers (ASP.NET Core also accepts "250"
    /// by default, which makes OpenAPI describe amounts as number-or-string), and enums travel as strings.
    /// </summary>
    public static IServiceCollection AddApiJson(this IServiceCollection services) =>
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });
}
