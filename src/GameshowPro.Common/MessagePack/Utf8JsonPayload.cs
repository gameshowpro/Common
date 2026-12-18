namespace GameshowPro.Common.MessagePack;

/// <summary>The UTF-8 JSON text that the JSON bridge formatters carry in a MessagePack bin.</summary>
internal static class Utf8JsonPayload
{
    public static ArrayBufferWriter<byte> Encode(JsonElement element)
    {
        ArrayBufferWriter<byte> json = new();
        using (Utf8JsonWriter jsonWriter = new(json))
        {
            element.WriteTo(jsonWriter);
        }

        return json;
    }

    public static ArrayBufferWriter<byte> Encode(JsonNode node)
    {
        ArrayBufferWriter<byte> json = new();
        using (Utf8JsonWriter jsonWriter = new(json))
        {
            node.WriteTo(jsonWriter);
        }

        return json;
    }

    public static byte[] RequireBytes(byte[]? bytes, string typeName)
        => bytes ?? throw new MessagePackSerializationException($"Expected binary payload for {typeName}.");

    public static JsonDocument ParseDocument(byte[] bytes)
        => JsonDocument.Parse(bytes);

    public static JsonNode ParseNode(byte[] bytes)
        => JsonNode.Parse(bytes) ?? throw new MessagePackSerializationException("Invalid JSON payload.");
}
