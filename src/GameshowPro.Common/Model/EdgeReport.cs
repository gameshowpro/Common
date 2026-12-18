namespace GameshowPro.Common.Model;

/// <summary>Represents a report of an edge event on a general-purpose input (GPI) pin.</summary>
/// <param name="Version">The version of this object, to aid backwards compatibility implementation if the type changes.</param>
/// <param name="Index">The zero-based index on the GPI which changed state.</param>
/// <param name="Ordinal">In the case of a faceoff, the zero-based ordinal of this trigger. 0 = 1st.</param>
/// <param name="TimeStamp">In the case of a faceoff, the high-precision interval elapsed since the faceoff started.</param>
/// <param name="IsRising">If this is rising edge (i.e. button is down) then true. If this is a falling edge (e.g. button coming back up) then false.</param>
/// <param name="IsTest">If this edge report is the result of test request then true, otherwise false.</param>
/// <param name="LockoutTimeRemaining">If this edge was treated as being locked out, the amount of time until the end of that lockout. Otherwise, null.</param>
[MessagePackObject, MessagePackFormatter(typeof(EdgeReportFormatter<,>))]
public record EdgeReport(int Version, int Index, int? Ordinal, TimeSpan? TimeStamp, bool IsRising, bool IsTest, TimeSpan? LockoutTimeRemaining);

/// <summary>
/// MessagePack formatter for <see cref="EdgeReport"/>: [MessagePack version, Version, Index, Ordinal, TimeStamp, IsRising, IsTest, LockoutTimeRemaining].
/// Readers need at least 7 elements and skip extra ones. The integer and <see cref="TimeSpan"/> members are written by the formatters the resolver serves.
/// </summary>
public sealed partial class EdgeReportFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, EdgeReport?>
{
    internal const byte MessagePackVersion = 1;
    private const int MinFieldCount = 7;
    private const int CurrentFieldCount = 8;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, int> _int = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, TimeSpan> _timeSpan = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _int = resolver.GetFormatter<TWriteBuffer, TReadBuffer, int>();
        _timeSpan = resolver.GetFormatter<TWriteBuffer, TReadBuffer, TimeSpan>();
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref EdgeReport? value)
    {
        int fieldCount = buffer.ReadArrayHeader(ref state);
        if (fieldCount < MinFieldCount)
        {
            throw new MessagePackSerializationException($"Expected at least {MinFieldCount} fields. Only found {fieldCount}");
        }
        byte messagePackVersion = buffer.ReadByte();
        if (messagePackVersion <= 0)
        {
            throw new MessagePackSerializationException("Expected at reported message pack version of at least 1");
        }
        int? version = buffer.ReadNullable(ref state, _int);
        if (version.HasValue)
        {
            int index = buffer.ReadInt32();
            int? ordinal = buffer.ReadNullable(ref state, _int);
            TimeSpan? timeStamp = buffer.ReadNullable(ref state, _timeSpan);
            bool isDown = buffer.ReadBoolean();
            bool isTest = buffer.ReadBoolean();
            TimeSpan? lockoutTimeRemaining =
                fieldCount > 7 ?
                    buffer.ReadNullable(ref state, _timeSpan)
                : null;

            for (int i = CurrentFieldCount; i < fieldCount; i++)
            {
                buffer.Skip();
            }

            value = new(version.Value, index, ordinal, timeStamp, isDown, isTest, lockoutTimeRemaining);
            return;
        }

        for (int i = 2; i < fieldCount; i++)
        {
            buffer.Skip();
        }
        value = null;
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, EdgeReport? value)
    {
        buffer.WriteArrayHeader(CurrentFieldCount);
        buffer.WriteByte(MessagePackVersion);
        buffer.WriteNullable(ref state, value?.Version, _int);
        if (value is not null)
        {
            buffer.WriteInt32(value.Index);
            buffer.WriteNullable(ref state, value.Ordinal, _int);
            buffer.WriteNullable(ref state, value.TimeStamp, _timeSpan);
            buffer.WriteBoolean(value.IsRising);
            buffer.WriteBoolean(value.IsTest);
            buffer.WriteNullable(ref state, value.LockoutTimeRemaining, _timeSpan);
        }
    }
}
