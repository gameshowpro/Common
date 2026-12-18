#pragma warning disable IDE0130 // Namespace does not match folder: the clock types are published in GameshowPro.Common.Model; moving them to match the Clocks folder would break consumers.
namespace GameshowPro.Common.Model;
#pragma warning restore IDE0130
// MsgPack104: these formatters own their wire form, which MessagePack 3 peers (and non-.NET emitters) write and read byte for
// byte. Strings are written and read directly so that an application's string formatter cannot change that form.
#pragma warning disable MsgPack104

/// <summary>A jump of the offset between the monotonic clock and the absolute (wall) clock, as seen by <see cref="AbsoluteClockMap"/>.</summary>
/// <param name="At">The UTC instant, on the new clock, at which the step was detected.</param>
/// <param name="Size">How far the wall clock jumped relative to the monotonic clock. Positive = the wall clock jumped forward.</param>
/// <remarks>Serialized as part of <see cref="ClockStatus"/>, by <see cref="ClockStatusFormatter{TWriteBuffer, TReadBuffer}"/> (which uses <see cref="ClockStepFormatter{TWriteBuffer, TReadBuffer}"/>).</remarks>
[MessagePackFormatter(typeof(ClockStepFormatter<,>))]
public sealed record ClockStep([property: DataMember] DateTimeOffset At, [property: DataMember] TimeSpan Size);

/// <summary>
/// What a machine can say about the clocks it stamps events with, so that a reader can decide whether two stamps are comparable
/// (see <see cref="OrderingSeparation"/>).
/// </summary>
/// <param name="MonotonicClockId">Names the monotonic ruler (machine and boot). See <see cref="MonotonicClock.Id"/>. Equal ids mean subtractable monotonic readings.</param>
/// <param name="AbsoluteClockId">Names the time source that disciplines the wall clock (for example "ntp:time.example.com"), or this machine's own free-running clock ("system:..."). Equal ids mean the wall clocks follow the same source.</param>
/// <param name="Quality">How well the wall clock is disciplined.</param>
/// <param name="EstimatedError">The time source's own estimate of the maximum error of the wall clock against it, null = unknown. Not a measurement.</param>
/// <param name="LastStep">The last time the wall clock jumped against the monotonic clock, null = none seen since this process started.</param>
/// <param name="UpdatedAt">When this status was last refreshed (UTC), null = unknown.</param>
/// <param name="Detail">A short human-readable reason for the quality, for logs. Null or empty if none.</param>
/// <remarks>
/// Wire evolution is append-only: members are only ever added at the end, and every member after <paramref name="EstimatedError"/> is optional.
/// MessagePack: an array [format version, MonotonicClockId, AbsoluteClockId, Quality, EstimatedError ticks, LastStep, UpdatedAt UTC ticks, Detail];
/// readers need at least 5 elements, supply defaults for missing later ones and skip extra ones. LastStep is [At UTC ticks, Size ticks].
/// System.Text.Json: camelCase properties (members are marked with <see cref="DataMemberAttribute"/> so the repository's opt-in
/// resolver includes them); a missing optional property takes its default and unknown properties are ignored.
/// </remarks>
[MessagePackObject, MessagePackFormatter(typeof(ClockStatusFormatter<,>))]
public sealed record ClockStatus(
    [property: DataMember] string MonotonicClockId,
    [property: DataMember] string AbsoluteClockId,
    [property: DataMember] ClockQuality Quality,
    [property: DataMember] TimeSpan? EstimatedError,
    [property: DataMember] ClockStep? LastStep = null,
    [property: DataMember] DateTimeOffset? UpdatedAt = null,
    [property: DataMember] string? Detail = null);

/// <summary>MessagePack formatter for <see cref="ClockStep"/>: [At UTC ticks, Size ticks, ...], or nil. Extra elements are skipped.</summary>
public sealed partial class ClockStepFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, ClockStep?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref ClockStep? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }
        int fieldCount = buffer.ReadArrayHeader(ref state);
        if (fieldCount < 2)
        {
            throw new MessagePackSerializationException($"Expected at least 2 fields. Only found {fieldCount}");
        }
        DateTimeOffset at = new(buffer.ReadInt64(), TimeSpan.Zero);
        TimeSpan size = new(buffer.ReadInt64());
        for (int i = 2; i < fieldCount; i++)
        {
            buffer.Skip();
        }
        value = new ClockStep(at, size);
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, ClockStep? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }
        buffer.WriteArrayHeader(2);
        buffer.WriteInt64(value.At.UtcTicks);
        buffer.WriteInt64(value.Size.Ticks);
    }
}

/// <summary>MessagePack formatter for <see cref="ClockStatus"/>, or nil. See the remarks on <see cref="ClockStatus"/> for the layout.</summary>
public sealed partial class ClockStatusFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, ClockStatus?>
{
    internal const byte FormatVersion = 1;
    private const int MinFieldCount = 5;
    private const int CurrentFieldCount = 8;
    private readonly ClockStepFormatter<TWriteBuffer, TReadBuffer> _step = new();

    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref ClockStatus? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }
        int fieldCount = buffer.ReadArrayHeader(ref state);
        if (fieldCount < MinFieldCount)
        {
            throw new MessagePackSerializationException($"Expected at least {MinFieldCount} fields. Only found {fieldCount}");
        }
        byte formatVersion = buffer.ReadByte();
        if (formatVersion < 1)
        {
            throw new MessagePackSerializationException("Expected a format version of at least 1");
        }
        string monotonicClockId = buffer.ReadString() ?? string.Empty;
        string absoluteClockId = buffer.ReadString() ?? string.Empty;
        ClockQuality quality = (ClockQuality)buffer.ReadInt32();
        TimeSpan? error = buffer.TryReadNil() ? null : new TimeSpan(buffer.ReadInt64());
        ClockStep? lastStep = null;
        DateTimeOffset? updatedAt = null;
        string? detail = null;
        if (fieldCount > 5)
        {
            state.Enter();
            _step.Deserialize(ref buffer, ref state, ref lastStep);
            state.Exit();
        }
        if (fieldCount > 6)
        {
            updatedAt = buffer.TryReadNil() ? null : new DateTimeOffset(buffer.ReadInt64(), TimeSpan.Zero);
        }
        if (fieldCount > 7)
        {
            detail = buffer.ReadString();
        }
        for (int i = CurrentFieldCount; i < fieldCount; i++)
        {
            buffer.Skip();
        }
        value = new ClockStatus(monotonicClockId, absoluteClockId, quality, error, lastStep, updatedAt, detail);
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, ClockStatus? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }
        buffer.WriteArrayHeader(CurrentFieldCount);
        buffer.WriteByte(FormatVersion);
        buffer.WriteString(value.MonotonicClockId);
        buffer.WriteString(value.AbsoluteClockId);
        buffer.WriteInt32((int)value.Quality);
        if (value.EstimatedError is TimeSpan error)
        {
            buffer.WriteInt64(error.Ticks);
        }
        else
        {
            buffer.WriteNil();
        }
        state.Enter();
        _step.Serialize(ref buffer, ref state, value.LastStep);
        state.Exit();
        if (value.UpdatedAt is DateTimeOffset updatedAt)
        {
            buffer.WriteInt64(updatedAt.UtcTicks);
        }
        else
        {
            buffer.WriteNil();
        }
        buffer.WriteString(value.Detail);
    }
}
