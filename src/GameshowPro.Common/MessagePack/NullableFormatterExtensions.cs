using SerializerFoundation;

namespace GameshowPro.Common.MessagePack;

/// <summary>
/// Writes and reads a nullable value type as nil or as the value, through the formatter of the underlying type.
/// </summary>
/// <remarks>
/// <para>
/// Inside a formatter, get the formatter of the underlying type once in <c>Initialize</c>, keep it in a field, and pass it on each call:
/// <c>_timeSpan = resolver.GetFormatter&lt;TWriteBuffer, TReadBuffer, TimeSpan&gt;();</c> then
/// <c>buffer.WriteNullable(ref state, value.Elapsed, _timeSpan)</c> and <c>buffer.ReadNullable(ref state, _timeSpan)</c>.
/// The call enters one nesting level of <c>state</c> around the formatter.
/// </para>
/// <para>
/// The reference-type counterparts are in <see cref="NullableReferenceFormatterExtensions"/>. C# does not allow overloads that differ
/// only in their generic constraints within one class, so the <c>struct</c> and <c>class</c> forms live in two classes.
/// </para>
/// </remarks>
public static class NullableFormatterExtensions
{
    /// <summary>Writes nil for null, otherwise <paramref name="value"/> through <paramref name="formatter"/>.</summary>
    public static void WriteNullable<TWriteBuffer, TReadBuffer, T>(this ref TWriteBuffer buffer, ref SerializeState state, T? value, IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> formatter)
        where TWriteBuffer : struct, IWriteBuffer, allows ref struct
        where TReadBuffer : struct, IReadBuffer, allows ref struct
        where T : struct
    {
        if (!value.HasValue)
        {
            buffer.WriteNil();
            return;
        }

        state.Enter();
        formatter.Serialize(ref buffer, ref state, value.Value);
        state.Exit();
    }

    /// <summary>Reads nil as null, otherwise a value through <paramref name="formatter"/>.</summary>
    public static T? ReadNullable<TWriteBuffer, TReadBuffer, T>(this ref TReadBuffer buffer, ref DeserializeState state, IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> formatter)
        where TWriteBuffer : struct, IWriteBuffer, allows ref struct
        where TReadBuffer : struct, IReadBuffer, allows ref struct
        where T : struct
    {
        if (buffer.TryReadNil())
        {
            return null;
        }

        T value = default;
        state.Enter();
        formatter.Deserialize(ref buffer, ref state, ref value);
        state.Exit();
        return value;
    }
}
