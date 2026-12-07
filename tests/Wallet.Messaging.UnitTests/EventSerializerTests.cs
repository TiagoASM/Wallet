using System.Text.Json;
using Wallet.Contracts.Transfers;

namespace Wallet.Messaging.UnitTests;

public class EventSerializerTests
{
    private static readonly TransferRequested Event = new()
    {
        OccurredAt = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero),
        CorrelationId = Guid.CreateVersion7(),
        TransferId = Guid.CreateVersion7(),
        RequestedBy = "alice",
        SourceAccountId = Guid.CreateVersion7(),
        DestinationAccountId = Guid.CreateVersion7(),
        Amount = 50.1234m,
        Currency = "EUR",
    };

    [Fact]
    public void RoundTrip_KeepsEveryField()
    {
        var json = EventSerializer.Serialize(Event);

        var restored = EventSerializer.Deserialize(EventSerializer.TypeName(Event), json);

        Assert.Equal(Event, restored);
    }

    [Fact]
    public void RoundTrip_TransferFailed_KeepsEveryField()
    {
        var failed = new TransferFailed
        {
            OccurredAt = Event.OccurredAt,
            CorrelationId = Event.TransferId,
            TransferId = Event.TransferId,
            RequestedBy = "alice",
            SourceAccountId = Event.SourceAccountId,
            DestinationAccountId = Event.DestinationAccountId,
            Amount = 50.1234m,
            Currency = "EUR",
            Status = "Released",
            Reason = "Transfer.FraudRejected",
            Description = "Blocked.",
        };

        var restored = EventSerializer.Deserialize("TransferFailed", EventSerializer.Serialize(failed));

        Assert.Equal(failed, restored);
    }

    [Fact]
    public void Serialize_WritesEnvelopeAndEventFieldsInCamelCase()
    {
        using var document = JsonDocument.Parse(EventSerializer.Serialize(Event));
        var root = document.RootElement;

        Assert.Equal(Event.EventId, root.GetProperty("eventId").GetGuid());
        Assert.Equal(Event.SourceAccountId, root.GetProperty("sourceAccountId").GetGuid());
        Assert.Equal(JsonValueKind.Number, root.GetProperty("amount").ValueKind);
        Assert.Equal(50.1234m, root.GetProperty("amount").GetDecimal());
    }

    [Fact]
    public void TypeName_IsTheShortRecordName()
    {
        Assert.Equal("TransferRequested", EventSerializer.TypeName(Event));
    }

    [Fact]
    public void Deserialize_UnknownType_ReturnsNull()
    {
        Assert.Null(EventSerializer.Deserialize("SomethingElse", EventSerializer.Serialize(Event)));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"transferId\":\"not-a-guid\"}")]
    [InlineData("{}")]
    public void Deserialize_InvalidJson_ReturnsNull(string json)
    {
        Assert.Null(EventSerializer.Deserialize("TransferRequested", json));
    }
}
