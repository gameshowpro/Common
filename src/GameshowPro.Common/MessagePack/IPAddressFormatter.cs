namespace GameshowPro.Common.MessagePack;

/// <summary>
/// Serializes <see cref="IPAddress"/> values as raw bytes (4 bytes for IPv4, 16 bytes for IPv6), or nil.
/// </summary>
/// <remarks>
/// MessagePack's own default chain writes an <see cref="IPAddress"/> as a string. This formatter keeps the binary form that
/// GameshowPro processes have always exchanged; <see cref="BclFormatterFactory"/> serves it ahead of the default chain.
/// To use it inside another formatter, create an instance directly (it holds no state) rather than asking the resolver,
/// which would hand out an application override instead.
/// </remarks>
public sealed partial class IPAddressFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, IPAddress?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, IPAddress? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        Span<byte> addressBuffer = stackalloc byte[16];
        if (!value.TryWriteBytes(addressBuffer, out int bytesWritten))
        {
            throw new MessagePackSerializationException("Failed to write IPAddress bytes.");
        }

        buffer.WriteBinary(addressBuffer[..bytesWritten]);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref IPAddress? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        byte[] bytes = buffer.ReadBinary() ?? throw new MessagePackSerializationException("Expected a binary payload for IPAddress.");
        value = bytes.Length is 4 or 16
            ? new IPAddress(bytes)
            : throw new MessagePackSerializationException($"Unexpected IPAddress payload length: {bytes.Length}.");
    }
}
