namespace GameshowPro.Common.MessagePack;

/// <summary>
/// Serializes <see cref="JsonNode"/> values as UTF-8 JSON in a MessagePack bin, or nil.
/// </summary>
public sealed partial class JsonNodeFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, JsonNode?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, JsonNode? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteBinary(Utf8JsonPayload.Encode(value).WrittenSpan);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref JsonNode? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        value = Utf8JsonPayload.ParseNode(Utf8JsonPayload.RequireBytes(buffer.ReadBinary(), nameof(JsonNode)));
    }
}

/// <summary>
/// Serializes <see cref="JsonObject"/> values as UTF-8 JSON in a MessagePack bin, or nil.
/// </summary>
public sealed partial class JsonObjectFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, JsonObject?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, JsonObject? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteBinary(Utf8JsonPayload.Encode(value).WrittenSpan);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref JsonObject? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        JsonNode node = Utf8JsonPayload.ParseNode(Utf8JsonPayload.RequireBytes(buffer.ReadBinary(), nameof(JsonObject)));
        value = node as JsonObject ?? throw new MessagePackSerializationException("Expected JSON object payload.");
    }
}

/// <summary>
/// Serializes <see cref="JsonArray"/> values as UTF-8 JSON in a MessagePack bin, or nil.
/// </summary>
public sealed partial class JsonArrayFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, JsonArray?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, JsonArray? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteBinary(Utf8JsonPayload.Encode(value).WrittenSpan);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref JsonArray? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        JsonNode node = Utf8JsonPayload.ParseNode(Utf8JsonPayload.RequireBytes(buffer.ReadBinary(), nameof(JsonArray)));
        value = node as JsonArray ?? throw new MessagePackSerializationException("Expected JSON array payload.");
    }
}

/// <summary>
/// Serializes <see cref="JsonDocument"/> values as UTF-8 JSON in a MessagePack bin, or nil. The caller disposes the document read.
/// </summary>
public sealed partial class JsonDocumentFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, JsonDocument?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, JsonDocument? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteBinary(Utf8JsonPayload.Encode(value.RootElement).WrittenSpan);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref JsonDocument? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        value = Utf8JsonPayload.ParseDocument(Utf8JsonPayload.RequireBytes(buffer.ReadBinary(), nameof(JsonDocument)));
    }
}

/// <summary>
/// Serializes <see cref="Nullable{JsonElement}"/> values as UTF-8 JSON in a MessagePack bin, or nil.
/// </summary>
public sealed partial class JsonElementFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, JsonElement?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, JsonElement? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteBinary(Utf8JsonPayload.Encode(value.Value).WrittenSpan);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref JsonElement? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        using JsonDocument document = Utf8JsonPayload.ParseDocument(Utf8JsonPayload.RequireBytes(buffer.ReadBinary(), nameof(JsonElement)));
        value = document.RootElement.Clone();
    }
}
