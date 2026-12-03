using System.Text.Json;

namespace Zrnko.ServiceDefaults.Messaging;

public static class EventSerializer
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web);

    public static BinaryData Serialize<TEvent>(TEvent @event) => BinaryData.FromObjectAsJson(@event, Options);

    public static TEvent Deserialize<TEvent>(BinaryData body) =>
        body.ToObjectFromJson<TEvent>(Options)
        ?? throw new JsonException($"Message body could not be deserialized to {typeof(TEvent).Name}.");
}
