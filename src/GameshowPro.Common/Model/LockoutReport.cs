namespace GameshowPro.Common.Model;

/// <param name="Version">The version of this object, to aid backwards compatibility implementation if the type changes.</param>
/// <param name="Index">The zero-based index on the GPI which changed state.</param>
/// <param name="TimeStamp">In the case of a faceoff, the high-precision interval elapsed since the faceoff started.</param>
/// <param name="IsLockedOut">If the lockout is beginning then true. If the lockout is ending, then false.</param>
[MessagePackObject, MessagePackFormatter(typeof(LockoutReportFormatter<,>))]
public record LockoutReport(int Version, int Index, TimeSpan TimeStamp, bool IsLockedOut);

/// <summary>
/// MessagePack formatter for <see cref="LockoutReport"/>: [MessagePack version, Version, Index, TimeStamp ticks, IsLockedOut].
/// Readers need at least 5 elements and skip extra ones. Version is written by the <see cref="int"/> formatter the resolver serves.
/// </summary>
public sealed partial class LockoutReportFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, LockoutReport?>
{
    internal const byte MessagePackVersion = 1;
    private const int CurrentFieldCount = 5;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, int> _int = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _int = resolver.GetFormatter<TWriteBuffer, TReadBuffer, int>();
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref LockoutReport? value)
    {
        int fieldCount = buffer.ReadArrayHeader(ref state);
        if (fieldCount < CurrentFieldCount)
        {
            throw new MessagePackSerializationException($"Expected at least {CurrentFieldCount} fields. Only found {fieldCount}");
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
            TimeSpan timeStamp = new(buffer.ReadInt64());
            bool isLockedOut = buffer.ReadBoolean();

            for (int i = CurrentFieldCount; i < fieldCount; i++)
            {
                buffer.Skip();
            }

            value = new(version.Value, index, timeStamp, isLockedOut);
            return;
        }

        for (int i = 2; i < fieldCount; i++)
        {
            buffer.Skip();
        }
        value = null;
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, LockoutReport? value)
    {
        buffer.WriteArrayHeader(CurrentFieldCount);
        buffer.WriteByte(MessagePackVersion);
        buffer.WriteNullable(ref state, value?.Version, _int);
        if (value is not null)
        {
            buffer.WriteInt32(value.Index);
            buffer.WriteInt64(value.TimeStamp.Ticks);
            buffer.WriteBoolean(value.IsLockedOut);
        }
    }
}
