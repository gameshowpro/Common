namespace GameshowPro.Common.MessagePack;

/// <summary>
/// Serializes <see cref="IPEndPoint"/> as [Address, Port], where Address is written by <see cref="IPAddressFormatter{TWriteBuffer, TReadBuffer}"/>, or nil.
/// Extra trailing elements are skipped on read.
/// </summary>
public sealed partial class IPEndPointFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, IPEndPoint?>
{
    private readonly IPAddressFormatter<TWriteBuffer, TReadBuffer> _address = new();

    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, IPEndPoint? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteArrayHeader(2);
        state.Enter();
        _address.Serialize(ref buffer, ref state, value.Address);
        state.Exit();
        buffer.WriteInt32(value.Port);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref IPEndPoint? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        int fieldCount = buffer.ReadArrayHeader(ref state);
        if (fieldCount < 2)
        {
            throw new MessagePackSerializationException($"Expected at least 2 fields for IPEndPoint. Found {fieldCount}.");
        }

        IPAddress? address = null;
        state.Enter();
        _address.Deserialize(ref buffer, ref state, ref address);
        state.Exit();
        int port = buffer.ReadInt32();

        for (int i = 2; i < fieldCount; i++)
        {
            buffer.Skip();
        }

        value = address is null
            ? throw new MessagePackSerializationException("Expected non-null IPAddress for IPEndPoint.")
            : new IPEndPoint(address, port);
    }
}
