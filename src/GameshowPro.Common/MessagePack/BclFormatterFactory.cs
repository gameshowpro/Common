namespace GameshowPro.Common.MessagePack;

/// <summary>
/// Serves Common's formatters for BCL types that MessagePack's default chain does not cover, or covers in another form:
/// <see cref="IPAddress"/>, <see cref="IPEndPoint"/>, <see cref="JsonNode"/>, <see cref="JsonObject"/>, <see cref="JsonArray"/>,
/// <see cref="JsonDocument"/>, <see cref="Nullable{JsonElement}"/>, <see cref="AssemblyName"/> and <see cref="Exception"/>.
/// </summary>
/// <remarks>
/// <para>
/// Put it ahead of <see cref="MessagePackFormatterFactory.Default"/> (or <see cref="MessagePackFormatterFactory.DefaultAot"/>) in a
/// chain. <see cref="GspMessagePack"/> builds such chains. The formatters are safe for Native AOT.
/// </para>
/// <para>
/// MessagePack 4's default chain has formatters of its own for <see cref="IPAddress"/> and <see cref="IPEndPoint"/> that write the
/// address as a string. Data written by Common carries the address as binary, so this factory must come first for both ends to agree.
/// </para>
/// <para>
/// A type is served only when it is the declared type exactly: a member declared as <see cref="InvalidOperationException"/> is not
/// served by the <see cref="Exception"/> formatter.
/// </para>
/// </remarks>
public sealed partial class BclFormatterFactory : MessagePackFormatterFactory
{
    /// <summary>The instance to compose into chains.</summary>
    public static readonly BclFormatterFactory Instance = new();

    /// <summary>Creates a new instance, for use with <see cref="MessagePackFormatterAttribute"/> on a single member. Chains use <see cref="Instance"/>.</summary>
    public BclFormatterFactory()
    {
    }

    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
    {
        if (type == typeof(IPAddress))
        {
            return new IPAddressFormatter<TWriteBuffer, TReadBuffer>();
        }

        if (type == typeof(IPEndPoint))
        {
            return new IPEndPointFormatter<TWriteBuffer, TReadBuffer>();
        }

        if (type == typeof(JsonNode))
        {
            return new JsonNodeFormatter<TWriteBuffer, TReadBuffer>();
        }

        if (type == typeof(JsonObject))
        {
            return new JsonObjectFormatter<TWriteBuffer, TReadBuffer>();
        }

        if (type == typeof(JsonArray))
        {
            return new JsonArrayFormatter<TWriteBuffer, TReadBuffer>();
        }

        if (type == typeof(JsonDocument))
        {
            return new JsonDocumentFormatter<TWriteBuffer, TReadBuffer>();
        }

        if (type == typeof(JsonElement?))
        {
            return new JsonElementFormatter<TWriteBuffer, TReadBuffer>();
        }

        if (type == typeof(AssemblyName))
        {
            return new AssemblyNameFormatter<TWriteBuffer, TReadBuffer>();
        }

        return type == typeof(Exception) ? new ExceptionFormatter<TWriteBuffer, TReadBuffer>() : null;
    }
}
