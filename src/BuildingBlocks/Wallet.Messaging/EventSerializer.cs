using System.Text.Json;
using Wallet.Contracts;

namespace Wallet.Messaging;

/// <summary>
/// Turns events into JSON and back. The event type travels next to the JSON (in a Kafka header),
/// so a consumer knows which record to build without guessing from the content.
/// </summary>
public static class EventSerializer
{
    // Every concrete event in Wallet.Contracts, by its short name ("TransferRequested").
    private static readonly Dictionary<string, Type> EventTypes = typeof(IntegrationEvent).Assembly
        .GetTypes()
        .Where(type => type is { IsAbstract: false } && type.IsSubclassOf(typeof(IntegrationEvent)))
        .ToDictionary(type => type.Name);

    public static string TypeName(IntegrationEvent integrationEvent) => TypeName(integrationEvent.GetType());

    public static string TypeName(Type eventType) => eventType.Name;

    public static string Serialize(IntegrationEvent integrationEvent) =>
        // The runtime type is passed so the derived properties are written, not only the envelope.
        JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(), MessagingJson.Options);

    /// <summary>Returns <c>null</c> for an unknown type or invalid JSON, so the caller can dead-letter the message.</summary>
    public static IntegrationEvent? Deserialize(string typeName, string json)
    {
        if (!EventTypes.TryGetValue(typeName, out var type))
        {
            return null;
        }

        try
        {
            return (IntegrationEvent?)JsonSerializer.Deserialize(json, type, MessagingJson.Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
