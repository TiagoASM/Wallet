using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wallet.Messaging;

/// <summary>The single place that defines how events look as JSON on Kafka.</summary>
public static class MessagingJson
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        // Read-only so no code can change the shared options; uses the default reflection-based serializer.
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
