# MessagePack

`GameshowPro.Common` 2.0 builds on MessagePack for C# 4 (`MessagePack` 4.1.1). Its MessagePack support lives in the `GameshowPro.Common.MessagePack` namespace:

- `GspMessagePack`, which builds the serializer options that GameshowPro processes exchange data with.
- `BclFormatterFactory`, with formatters for BCL types that MessagePack's default chain does not cover, or covers in another form.
- Formatters for Common's own types (`ServiceState`, `ClockStatus`, `EdgeReport`, `LockoutReport`), named by `[MessagePackFormatter]` on each type, so they need no configuration.
- `WriteNullable` and `ReadNullable`, helpers for formatters that write a nullable member through another formatter.

Upgrading from Common 1.x and MessagePack 3: see [Upgrading, 2.0](upgrading.md#20).

## Wire compatibility

Every formatter in Common writes the same bytes as it did on MessagePack 3, and reads what MessagePack 3 builds wrote, so processes on Common 1.x and on Common 2.0 exchange data in both directions. `TestMessagePackGolden` pins every formatter and model as bytes captured from the MessagePack 3 build (`MessagePackGoldenHex`), through both the JIT and the Native AOT options, and the Native AOT smoke test (`GameshowPro.Common.AotSmoke`) checks the same bytes in a published AOT executable. A change to one of those constants is a wire break.

## Options

Build options once and keep them, in a static field or a singleton service. A resolver creates and caches formatters, so building options per call is slow. Options derived with `with { ... }` share the resolver and are cheap.

| Member | Chain | Native AOT |
| --- | --- | --- |
| `GspMessagePack.Options` | `BclFormatterFactory`, `Default` | No |
| `GspMessagePack.AotOptions` | `BclFormatterFactory`, `DefaultAot` | Yes |
| `CreateOptions(params MessagePackFormatterFactory[] appFactories)` | `appFactories`, `BclFormatterFactory`, `Default` | No |
| `CreateAotOptions(params MessagePackFormatterFactory[] appFactories)` | `appFactories`, `BclFormatterFactory`, `DefaultAot` | Yes |
| `CreateResolver(...)`, `CreateAotResolver(...)` | As above, the resolver alone | As above |
| `CreateFactory(...)`, `CreateAotFactory(...)` | As above, the chain alone, for composing further | As above |
| `CreateLenientResolver(MessagePackFormatterFactory chain)` | A chain the caller composed | Depends on the chain |
| `CreateTypelessOptions(Type[] allowedTypes, params MessagePackFormatterFactory[] appFactories)` | Typeless `object`, `appFactories`, `BclFormatterFactory`, `Default` | No |
| `CreateTypelessOptions(TypelessTypeLoader typeLoader, params MessagePackFormatterFactory[] appFactories)` | As above, with the caller's type loader | No |

`Default` and `DefaultAot` are `MessagePackFormatterFactory.Default` and `MessagePackFormatterFactory.DefaultAot`. The first factory that serves a type wins, so an application factory can override any of Common's formatters, including those named by `[MessagePackFormatter]` on Common's types, and the override applies to members of other types as well.

Every resolver built here is lenient in the way MessagePack 3 was: `ValidateNullableAnnotations` and `ValidateRequiredMembers` are off. A MessagePack 3 peer can send nil in a member declared non-nullable, or leave out a member that MessagePack 4 treats as required (a constructor parameter without a default value), and MessagePack 4 rejects both by default. Use these options, or `CreateLenientResolver` for a chain of your own, for data that crosses process boundaries.

The members that use the JIT chain carry `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]`, so a trimmed or Native AOT application gets a build warning where it uses them. `Default` creates formatters through reflection at run time; `DefaultAot` serves source-generated and built-in formatters only. Under `DefaultAot`, a type that is only ever the root of a call, such as `List<Person>`, must be declared with `[MessagePackSerializable(typeof(List<Person>))]` on a partial class; see the MessagePack README.

### A process without formatters of its own

```csharp
using GameshowPro.Common.MessagePack;
using MessagePack;

byte[] bytes = MessagePackSerializer.Serialize(state, GspMessagePack.Options);
ServiceState? back = MessagePackSerializer.Deserialize<ServiceState>(bytes, GspMessagePack.Options);
```

### A process with its own factory

```csharp
using GameshowPro.Common.MessagePack;
using MessagePack;

public static class MyMessagePack
{
    public static readonly MessagePackSerializerOptions Options = GspMessagePack.CreateOptions(MyFormatterFactory.Instance);
}
```

A library that ships formatters exposes its factory, and the application passes all of them, its own first: `GspMessagePack.CreateOptions(AppFormatterFactory.Instance, LibraryFormatterFactory.Instance)`.

### Typeless

Typeless options write the .NET type name of the value in each `object` slot, so the reader gets the same type back. Only the listed types are read; a payload that names any other type fails to read. List every type that can appear in an `object` slot, including `DateTime`, `Guid`, enums and collections. `bool`, the integer types, `float`, `double`, `string` and `byte[]` need no entry.

```csharp
public static readonly MessagePackSerializerOptions HubOptions = GspMessagePack.CreateTypelessOptions(
    [typeof(TriggerDefinition), typeof(ServiceState), typeof(DateTime)],
    MyFormatterFactory.Instance);
```

These options are wire-compatible with the MessagePack 3 composition `CompositeResolver.Create(appResolvers..., TypelessObjectResolver.Instance)`: only `object` slots change, and `DateTime` keeps the standard timestamp form. They are not `MessagePackFormatterFactory.WithTypeless(...)`, which reproduces `MessagePackSerializer.Typeless` instead and writes every `DateTime`, in any member, as a .NET binary int64 that a MessagePack 3 peer on the composition above cannot read. Typeless is not available on Native AOT.

To read a type that has been renamed, pass a `TypelessTypeLoader` of your own (`TypelessTypeLoader.Create(...)`). Do not use `TypelessTypeLoader.LoadAnyType()`: it loads any type a payload names.

### SignalR

`MessagePack.SignalR` 4.1.1 replaces `Microsoft.AspNetCore.SignalR.Protocols.MessagePack`; remove the Microsoft package. The extension methods are in the `MessagePack.SignalR` namespace and take the options directly, on the server and on the client:

```csharp
using MessagePack.SignalR;

builder.Services.AddSignalR().AddMessagePackProtocol(MyMessagePack.Options);

HubConnection connection = new HubConnectionBuilder()
    .WithUrl(uri)
    .AddMessagePackProtocol(MyMessagePack.Options)
    .Build();
```

The `options => options.SerializerOptions = ...` form also exists. A hub that called `AddMessagePackProtocol()` without options keeps doing so: `MessagePack.SignalR`'s default options follow Microsoft's protocol (types without attributes as maps of member names, enums as names, no nullable validation), so the wire is unchanged.

## BclFormatterFactory

| Type | Form |
| --- | --- |
| `IPAddress?` | bin of 4 bytes (IPv4) or 16 bytes (IPv6) |
| `IPEndPoint?` | `[Address, Port]`, the address as above |
| `JsonNode?`, `JsonObject?`, `JsonArray?` | bin of UTF-8 JSON |
| `JsonDocument?`, `JsonElement?` | bin of UTF-8 JSON |
| `AssemblyName?` | its display name (`FullName`, else `Name`) |
| `Exception?` | `[class name, message, stack trace, inner exception]`; read as `ExceptionFormatter.FormattedException` |

Each formatter writes nil for null. A type is served only when it is the declared type exactly: a member declared as `InvalidOperationException` is not served by the `Exception` formatter.

MessagePack 4's default chain has formatters of its own for `IPAddress` and `IPEndPoint` that write the address as a string. GameshowPro data carries the address as binary, so `BclFormatterFactory` must come before the default chain, as it does in every chain `GspMessagePack` builds.

Outside those chains, for example under `MessagePack.SignalR`'s default options, name the factory on the member:

```csharp
[MessagePackObject]
public class DeviceInfo
{
    [Key(0), MessagePackFormatter(typeof(BclFormatterFactory))]
    public IPAddress? Address { get; set; }
}
```

## Writing a formatter

A MessagePack 4 formatter is a partial class generic over the write and read buffers, which serializes one type. Name it with `[MessagePackFormatter(typeof(MyTypeFormatter<,>))]` on the type, or serve it from a factory. The source generator adds the buffer constraints. Use the buffer only through its `ref` parameter.

```csharp
using GameshowPro.Common.MessagePack;
using MessagePack;

[MessagePackFormatter(typeof(MyTypeFormatter<,>))]
public sealed record MyType(int? Version, TimeSpan? Elapsed, string? Name);

public sealed partial class MyTypeFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, MyType?>
{
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, int> _int = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, TimeSpan> _timeSpan = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, string> _string = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _int = resolver.GetFormatter<TWriteBuffer, TReadBuffer, int>();
        _timeSpan = resolver.GetFormatter<TWriteBuffer, TReadBuffer, TimeSpan>();
        _string = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, MyType? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteArrayHeader(3);
        buffer.WriteNullable(ref state, value.Version, _int);
        buffer.WriteNullable(ref state, value.Elapsed, _timeSpan);
        buffer.WriteNullable(ref state, value.Name, _string);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref MyType? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        int count = buffer.ReadArrayHeader(ref state);
        if (count < 3)
        {
            throw new MessagePackSerializationException($"Expected at least 3 fields. Found {count}.");
        }

        int? version = buffer.ReadNullable(ref state, _int);
        TimeSpan? elapsed = buffer.ReadNullable(ref state, _timeSpan);
        string? name = buffer.ReadNullable(ref state, _string);
        for (int i = 3; i < count; i++)
        {
            buffer.Skip();
        }

        value = new MyType(version, elapsed, name);
    }
}
```

Rules:

- Get the formatters of other types once, in `Initialize`, and keep them in fields.
- Surround each call into another formatter with `state.Enter()` and `state.Exit()`. `WriteNullable` and `ReadNullable` do it for you.
- Read array and map headers with `ReadArrayHeader(ref state)` and `ReadMapHeader(ref state)`.
- Assign the result to the `ref value` parameter; there is no return value.
- To reuse one of Common's formatters inside your own and keep its exact form, create it directly; it holds no state: `private readonly IPAddressFormatter<TWriteBuffer, TReadBuffer> _address = new();`. Asking the resolver would hand out an application override instead.
- The analyzer reports `MsgPack104` where a formatter writes or reads a string directly instead of through the resolver's string formatter. Where the string is the formatter's own wire form (a name, an id, a fixed contract), suppress it for the file with `#pragma warning disable MsgPack104` and a comment saying why.

### The nullable helpers

`WriteNullable` writes nil for null and otherwise calls the formatter; `ReadNullable` reads nil as null and otherwise calls the formatter. `NullableFormatterExtensions` holds the forms for value types and `NullableReferenceFormatterExtensions` the forms for reference types, because C# does not allow overloads that differ only in their constraints within one class. In generic code, constrain the type parameter to `struct` or `class` so that the call binds.

They are extensions on the formatter buffers, so they work only inside a formatter. On a hand-built `MessagePackWriter` or `MessagePackReader`, write `if (value is null) writer.WriteNil(); else writer.Serialize(value.Value, options);` and read `reader.TryReadNil() ? null : reader.Deserialize<T>(options)`.

### Integer widths

The `WriteInt16`, `WriteInt32`, `WriteInt64`, `WriteUInt16`, `WriteUInt32` and `WriteUInt64` methods of MessagePack 4 write the smallest form. The methods of the same names on MessagePack 3's `MessagePackWriter`, and its `WriteInt8` and `WriteUInt8`, wrote the full width. Where MessagePack 3 code called one of those, use the `WriteForced...` method to keep the bytes; where it called `Write(...)`, use the plain method. Readers accept any width. For example, a `TimeSpan` formatter that MessagePack 3 wrote with `writer.WriteInt64(value.Ticks)`:

```csharp
public sealed partial class FixedTimeSpanFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, TimeSpan>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, TimeSpan value)
        => buffer.WriteForcedInt64(value.Ticks);

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref TimeSpan value)
        => value = new TimeSpan(buffer.ReadInt64());
}
```

### A factory

```csharp
public sealed partial class MyFormatterFactory : MessagePackFormatterFactory
{
    public static readonly MyFormatterFactory Instance = new();

    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
        => type == typeof(TimeSpan) ? new FixedTimeSpanFormatter<TWriteBuffer, TReadBuffer>() : null;
}
```

A factory serves every use of the type, including members of `[MessagePackObject]` types and of Common's types, under both the JIT and the AOT chains. To change one member only, put `[MessagePackFormatter(typeof(FixedTimeSpanFormatter<,>))]` on that member instead.

## Common's types

| Type | Formatter | Form |
| --- | --- | --- |
| `ServiceState` | `ServiceState.MsgPackResolver<,>` | `[Key, Name?, AggregateState (uint8), Detail?, Progress?, Children[]]`; null is an empty array |
| `ClockStatus` | `ClockStatusFormatter<,>` | See the remarks on `ClockStatus` and [Clocks](clocks.md) |
| `ClockStep` | `ClockStepFormatter<,>` | `[At UTC ticks, Size ticks]` |
| `EdgeReport` | `EdgeReportFormatter<,>` | `[1, Version, Index, Ordinal?, TimeStamp?, IsRising, IsTest, LockoutTimeRemaining?]` |
| `LockoutReport` | `LockoutReportFormatter<,>` | `[1, Version, Index, TimeStamp ticks, IsLockedOut]` |
| `TriggerDefinition`, `TriggerRandomRequest`, `TriggerRandomResponse` | Generated (`[MessagePackObject]`) | Arrays in key order |

Readers skip elements beyond the ones they know, so these forms can only grow at the end.

### The `ServiceState` wire format is a frozen cross-language contract

`ServiceState.MsgPackResolver<,>` does not just serve C#-to-C# hops: TriggerGate's ESP32 firmware emits the format from C (`cmp`), and Rust engines emit it via `gsp-engine-ipc`'s `service_state` module for the EngineIpc intrinsic status notification. Treat it exactly like an int-keyed record: **additive evolution only**. Append fields (readers already skip extras beyond the current field count); never reorder, remove, or retype. Each node is:

```text
[ key: str, name: str|nil, state: uint8, detail: str|nil, progress: f64|nil, children: node[] ]
```

The state is always the two-byte uint8 form (`0xCC nn`), and readers accept any integer form. The strings and the progress are written directly, not through the resolver, so an application's string or double formatter cannot change the format.

Key is field 0, matching the leading `key` parameter of every `ServiceState` constructor. History note (2026-07): `Serialize` wrote `Name` first while `Deserialize` bound field 0 to `key`, silently swapping the two across any hop where they differed, which was masked because most trees set `Key == Name`. Fixed in this repo; external emitters were already effectively key-first (ESP32 writes identical key/name strings). Cross-language byte-compatibility is regression-guarded by the golden tests in the EngineIpc repo.
