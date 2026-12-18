// Explicit usings: this file is also compiled into GameshowPro.Common.AotSmoke, which has none of the test project's global usings.
using System.Net;
using GameshowPro.Common.MessagePack;
using GameshowPro.Common.Model;
using MessagePack;

namespace GameshowPro.Common.Test;

/// <summary>A value written field by field with the nullable helpers, to pin what they write. Compiled into the Native AOT smoke test as well.</summary>
[MessagePackFormatter(typeof(NullableSequenceFormatter<,>))]
public sealed record NullableSequence(int? A, int? B, int? C, TimeSpan? D, TimeSpan? E, double? F, bool? G, string? H, string? I, IPAddress? J, IPAddress? K, TriggerDefinition? L);

/// <summary>Writes <see cref="NullableSequence"/> with <see cref="NullableFormatterExtensions"/> and <see cref="NullableReferenceFormatterExtensions"/>.</summary>
public sealed partial class NullableSequenceFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, NullableSequence?>
{
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, int> _int = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, TimeSpan> _timeSpan = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, double> _double = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, bool> _bool = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, string> _string = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, IPAddress> _address = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, TriggerDefinition> _trigger = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _int = resolver.GetFormatter<TWriteBuffer, TReadBuffer, int>();
        _timeSpan = resolver.GetFormatter<TWriteBuffer, TReadBuffer, TimeSpan>();
        _double = resolver.GetFormatter<TWriteBuffer, TReadBuffer, double>();
        _bool = resolver.GetFormatter<TWriteBuffer, TReadBuffer, bool>();
        _string = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string>();
        _address = resolver.GetFormatter<TWriteBuffer, TReadBuffer, IPAddress>();
        _trigger = resolver.GetFormatter<TWriteBuffer, TReadBuffer, TriggerDefinition>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, NullableSequence? value)
    {
        ArgumentNullException.ThrowIfNull(value);
        buffer.WriteArrayHeader(12);
        buffer.WriteNullable(ref state, value.A, _int);
        buffer.WriteNullable(ref state, value.B, _int);
        buffer.WriteNullable(ref state, value.C, _int);
        buffer.WriteNullable(ref state, value.D, _timeSpan);
        buffer.WriteNullable(ref state, value.E, _timeSpan);
        buffer.WriteNullable(ref state, value.F, _double);
        buffer.WriteNullable(ref state, value.G, _bool);
        buffer.WriteNullable(ref state, value.H, _string);
        buffer.WriteNullable(ref state, value.I, _string);
        buffer.WriteNullable(ref state, value.J, _address);
        buffer.WriteNullable(ref state, value.K, _address);
        buffer.WriteNullable(ref state, value.L, _trigger);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref NullableSequence? value)
    {
        int count = buffer.ReadArrayHeader(ref state);
        if (count != 12)
        {
            throw new MessagePackSerializationException($"Expected 12 elements. Found {count}.");
        }
        value = new NullableSequence(
            buffer.ReadNullable(ref state, _int),
            buffer.ReadNullable(ref state, _int),
            buffer.ReadNullable(ref state, _int),
            buffer.ReadNullable(ref state, _timeSpan),
            buffer.ReadNullable(ref state, _timeSpan),
            buffer.ReadNullable(ref state, _double),
            buffer.ReadNullable(ref state, _bool),
            buffer.ReadNullable(ref state, _string),
            buffer.ReadNullable(ref state, _string),
            buffer.ReadNullable(ref state, _address),
            buffer.ReadNullable(ref state, _address),
            buffer.ReadNullable(ref state, _trigger));
    }
}
