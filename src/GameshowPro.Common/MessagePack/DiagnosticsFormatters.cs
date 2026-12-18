namespace GameshowPro.Common.MessagePack;
// MsgPack104: these formatters own their wire form, which MessagePack 3 peers (and non-.NET emitters) write and read byte for
// byte. Strings are written and read directly so that an application's string formatter cannot change that form.
#pragma warning disable MsgPack104

/// <summary>
/// Serializes <see cref="AssemblyName"/> as its display name string, or nil.
/// </summary>
public sealed partial class AssemblyNameFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, AssemblyName?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, AssemblyName? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteString(value.FullName ?? value.Name);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref AssemblyName? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        string? displayName = buffer.ReadString();
        value = string.IsNullOrWhiteSpace(displayName)
            ? throw new MessagePackSerializationException("Expected a valid AssemblyName display string.")
            : new AssemblyName(displayName);
    }
}

/// <summary>
/// Serializes exceptions into a safe DTO shape: [class name, message, stack trace, inner exception], or nil.
/// Reading produces an <see cref="ExceptionFormatter.FormattedException"/>; extra trailing elements are skipped.
/// </summary>
public sealed partial class ExceptionFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, Exception?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, Exception? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteArrayHeader(4);
        buffer.WriteString(value.GetType().FullName ?? value.GetType().Name);
        buffer.WriteString(value.Message);
        buffer.WriteString(value.StackTrace);
        state.Enter();
        Serialize(ref buffer, ref state, value.InnerException);
        state.Exit();
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref Exception? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        int count = buffer.ReadArrayHeader(ref state);
        if (count < 4)
        {
            throw new MessagePackSerializationException($"Expected at least 4 fields for Exception DTO. Found {count}.");
        }

        string className = buffer.ReadString() ?? nameof(Exception);
        string message = buffer.ReadString() ?? string.Empty;
        string? stackTrace = buffer.ReadString();
        Exception? inner = null;
        state.Enter();
        Deserialize(ref buffer, ref state, ref inner);
        state.Exit();

        for (int i = 4; i < count; i++)
        {
            buffer.Skip();
        }

        value = new ExceptionFormatter.FormattedException(className, message, stackTrace, inner);
    }
}

/// <summary>
/// Holds <see cref="FormattedException"/>, the exception that <see cref="ExceptionFormatter{TWriteBuffer, TReadBuffer}"/> reads.
/// </summary>
/// <remarks>
/// The type keeps the name it had with MessagePack 3 (<c>ExceptionFormatter.FormattedException</c>), so code that catches it is
/// unchanged, and a received exception that is sent on again carries the same class name as before.
/// </remarks>
public static class ExceptionFormatter
{
    /// <summary>An exception read from MessagePack: the original class name, message and stack trace, with its inner exception.</summary>
    public sealed class FormattedException : Exception
    {
        /// <summary>The full name of the original exception type.</summary>
        public string ClassName { get; }

        /// <summary>The stack trace of the original exception, if it had one.</summary>
        public string? CapturedStackTrace { get; }

        internal FormattedException(string className, string message, string? capturedStackTrace, Exception? innerException)
            : base(message, innerException)
        {
            ClassName = className;
            CapturedStackTrace = capturedStackTrace;
        }

        public override string? StackTrace => CapturedStackTrace ?? base.StackTrace;
        public override string ToString() => $"{ClassName}: {Message}";
    }
}
