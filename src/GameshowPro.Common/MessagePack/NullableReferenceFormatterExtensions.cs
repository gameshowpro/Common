using SerializerFoundation;

namespace GameshowPro.Common.MessagePack;

/// <summary>
/// Writes and reads a reference type as nil or as the value, through the formatter of the type.
/// </summary>
/// <remarks>
/// The value-type counterparts, and the reason the two are separate classes, are described on <see cref="NullableFormatterExtensions"/>.
/// In unconstrained generic code, constrain the type parameter to <c>struct</c> or <c>class</c> so that the call binds.
/// </remarks>
public static class NullableReferenceFormatterExtensions
{
    /// <summary>Writes nil for null, otherwise <paramref name="value"/> through <paramref name="formatter"/>.</summary>
    public static void WriteNullable<TWriteBuffer, TReadBuffer, T>(this ref TWriteBuffer buffer, ref SerializeState state, T? value, IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> formatter)
        where TWriteBuffer : struct, IWriteBuffer, allows ref struct
        where TReadBuffer : struct, IReadBuffer, allows ref struct
        where T : class
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        state.Enter();
        formatter.Serialize(ref buffer, ref state, value);
        state.Exit();
    }

    /// <summary>Reads nil as null, otherwise a value through <paramref name="formatter"/>.</summary>
    public static T? ReadNullable<TWriteBuffer, TReadBuffer, T>(this ref TReadBuffer buffer, ref DeserializeState state, IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> formatter)
        where TWriteBuffer : struct, IWriteBuffer, allows ref struct
        where TReadBuffer : struct, IReadBuffer, allows ref struct
        where T : class
    {
        if (buffer.TryReadNil())
        {
            return null;
        }

        T value = null!;
        state.Enter();
        formatter.Deserialize(ref buffer, ref state, ref value);
        state.Exit();
        return value;
    }
}
