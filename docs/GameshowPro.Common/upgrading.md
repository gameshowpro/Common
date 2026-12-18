# Upgrading GameshowPro.Common

## 2.0

Common 2.0 moves from MessagePack for C# 3 (`MessagePack` 3.1.12) to MessagePack for C# 4 (`MessagePack` 4.1.1). MessagePack 4 is a redesign: resolvers became factories, formatters are generic over the buffers they write to and read from, and the source generator and Native AOT support are built in. The API changes are source-breaking, so this is a major version for every Common package. Common 1.8 was never released; its change, a "v" prefix on standalone version numbers in `GameshowPro.Common.Blazor` (`GspVersionText.Display`), ships in 2.0.

MessagePack's own migration guide covers the general changes: [Migrating from MessagePack v3 to v4](https://github.com/Cysharp/MessagePack-CSharp/blob/master/doc/migrating_v3-v4.md). This section covers what Common changes and what GameshowPro code needs.

### Wire compatibility

The wire format is unchanged. A process on Common 2.0 and a process on Common 1.x exchange MessagePack data in both directions, including SignalR hub messages and typeless `object` slots, so the processes of a system can be upgraded one at a time. Every formatter in Common writes the same bytes as before; the golden tests pin them (see [MessagePack](messagepack.md#wire-compatibility)). A formatter of your own keeps its bytes only if you port it carefully (see [Integer widths](#integer-widths) below); add golden tests on the MessagePack 3 build before you port it.

### One MessagePack per process

Every assembly in a process that uses MessagePack must be built against MessagePack 4. An assembly built against MessagePack 3 that calls the serializer or ships formatters fails at run time with `TypeLoadException` or `MissingMethodException`, with no warning at restore or build. Upgrade the libraries a process uses before, or together with, the process.

A library built against MessagePack 3 that only declares attributes (`[MessagePackObject]`, `[Key]`) keeps working: Common references `MessagePack.Annotations` 4.1.1, a type-forwarding shim, so its attributes resolve to MessagePack 4.

### Packages

- `MessagePack` 3.x: 4.1.1, which comes through Common. Remove a direct reference, or raise it to 4.1.1.
- `MessagePack.Annotations`: 4.1.1 comes through Common. Remove a direct reference to 3.x.
- `MessagePackAnalyzer`, and a `MessagePackAnalyzer.json` additional file: remove. The analyzers are in the `MessagePack` package.
- `Microsoft.AspNetCore.SignalR.Protocols.MessagePack`: replace with `MessagePack.SignalR` 4.1.1, in the server and in every .NET client. `AddMessagePackProtocol` keeps its shape, in the `MessagePack.SignalR` namespace; see [SignalR](#signalr).

### Common's API

| 1.x | 2.0 |
| --- | --- |
| `BclFormatterResolver.Instance` | `BclFormatterFactory.Instance` |
| `ConfigurableFormatterResolver` | Removed. Write a `MessagePackFormatterFactory` and pass it to `GspMessagePack.CreateOptions`. |
| `MessagePackSerializerOptions.Standard.WithResolver(CompositeResolver.Create(BclFormatterResolver.Instance, StandardResolver.Instance))` | `GspMessagePack.Options` |
| `CompositeResolver.Create(myFormatters, [myResolvers..., BclFormatterResolver.Instance, StandardResolver.Instance])` | `GspMessagePack.CreateOptions(myFactories...)` |
| `CompositeResolver.Create([], [myResolvers..., TypelessObjectResolver.Instance])` | `GspMessagePack.CreateTypelessOptions(allowedTypes, myFactories...)` |
| `IPAddressFormatter.Instance`, `IPEndPointFormatter.Instance`, `ExceptionFormatter.Instance`, ... | `new IPAddressFormatter<TWriteBuffer, TReadBuffer>()` and so on, inside a formatter |
| `EdgeReportFormatter.Instance`, `ClockStatusFormatter.Instance`, `ClockStepFormatter.Instance`, `LockoutReportFormatter.s_instance` | `EdgeReportFormatter<,>`, `ClockStatusFormatter<,>`, `ClockStepFormatter<,>`, `LockoutReportFormatter<,>`, named by `[MessagePackFormatter]` on their types |
| `ServiceState.MsgPackResolver` | `ServiceState.MsgPackResolver<,>` |
| `ExceptionFormatter.FormattedException` | Unchanged |
| `writer.WriteNullable(value, options)`, `reader.ReadNullable<T>(options)` | `buffer.WriteNullable(ref state, value, formatter)`, `buffer.ReadNullable(ref state, formatter)` |

The formatters keep their names, with two type parameters for the buffers. `ClockStep` now names its formatter too, so it can be serialized on its own.

MessagePack 4 has formatters of its own named `IPAddressFormatter<,>` and `IPEndPointFormatter<,>` in `MessagePack.Formatters`. A file that imports both `MessagePack.Formatters` and `GameshowPro.Common.MessagePack` and names one of them gets CS0104; drop the `MessagePack.Formatters` import, which MessagePack 4 code rarely needs, or qualify the name.

### Options

MessagePack 4 has no process-wide default: `MessagePackSerializer.DefaultOptions` is gone, and a call without options uses `MessagePackSerializerOptions.Default`. Build options once with `GspMessagePack`, keep them in a static field, and pass them to every call. Common's own types name their formatters with `[MessagePackFormatter]`, so they serialize under any options.

Use Common's options, rather than `MessagePackSerializerOptions.Default`, for data that crosses process boundaries. They are lenient in the way MessagePack 3 was: MessagePack 4 rejects nil in a member declared non-nullable, and a payload that leaves out a member bound to a constructor parameter without a default value, and a MessagePack 3 peer can send both. For a chain of your own, wrap it with `GspMessagePack.CreateLenientResolver(chain)`.

`WithSecurity(MessagePackSecurity.UntrustedData)` is gone: MessagePack 4 always applies its protections for untrusted data. The depth limit, `MessagePackSecurity.MaximumObjectGraphDepth` before, is `options with { MaxDepth = ... }`, 500 by default.

### Serializer calls

- `Deserialize<T>(ReadOnlyMemory<byte>, ...)`: pass `memory.Span`.
- The `CancellationToken` parameters of the synchronous `Serialize` and `Deserialize` are gone. Remove the argument.
- `Serialize(ref writer, value, options)` and `Deserialize<T>(ref reader, options)`: `writer.Serialize(value, options)` and `reader.Deserialize<T>(options)`.
- `new MessagePackWriter(bufferWriter)` ... `Flush()`: `new MessagePackWriter()` ... `ToArray()` or `WriteTo(...)`, or `BufferWriterWriteBuffer` to write into an `IBufferWriter<byte>` without a copy.
- `reader.Consumed`: `reader.BytesConsumed`. `writer.Write(x)`: the method named for the type, such as `WriteInt32`, `WriteString` or `WriteBinary`.

### Formatters

A formatter is a partial class generic over the buffers. It takes no options: it gets the formatters of other types from the resolver in `Initialize`, and assigns its result to a `ref` parameter. The generator adds the buffer constraints.

Before:

```csharp
public sealed class PointFormatter : IMessagePackFormatter<Point?>
{
    public void Serialize(ref MessagePackWriter writer, Point? value, MessagePackSerializerOptions options)
    {
        writer.WriteArrayHeader(2);
        writer.Write(value!.X);
        writer.WriteNullable(value.Label, options);
    }

    public Point? Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
    {
        int count = reader.ReadArrayHeader();
        int x = reader.ReadInt32();
        string? label = reader.ReadNullable<string>(options);
        for (int i = 2; i < count; i++)
        {
            reader.Skip();
        }
        return new Point(x, label);
    }
}
```

After:

```csharp
public sealed partial class PointFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, Point?>
{
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, string> _string = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
        => _string = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string>();

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, Point? value)
    {
        buffer.WriteArrayHeader(2);
        buffer.WriteInt32(value!.X);
        buffer.WriteNullable(ref state, value.Label, _string);
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref Point? value)
    {
        int count = buffer.ReadArrayHeader(ref state);
        int x = buffer.ReadInt32();
        string? label = buffer.ReadNullable(ref state, _string);
        for (int i = 2; i < count; i++)
        {
            buffer.Skip();
        }
        value = new Point(x, label);
    }
}
```

Name the formatter on the type with `[MessagePackFormatter(typeof(PointFormatter<,>))]`, or serve it from a `MessagePackFormatterFactory` and pass the factory to `GspMessagePack.CreateOptions`. Surround each direct call into another formatter with `state.Enter()` and `state.Exit()`; the nullable helpers do that themselves. The full pattern, with a factory, is in [Writing a formatter](messagepack.md#writing-a-formatter).

### Integer widths

On MessagePack 3's `MessagePackWriter`, `Write(long)` wrote the smallest form, but `WriteInt64(long)`, and likewise `WriteInt16`, `WriteInt32`, `WriteUInt16`, `WriteUInt32`, `WriteUInt64`, `WriteInt8` and `WriteUInt8`, wrote the full width. In MessagePack 4, `WriteInt64` and the others of those names write the smallest form, and the full-width writers are `WriteForcedInt64`, `WriteForcedUInt8` and so on. Port `writer.Write(x)` to the plain method, and `writer.WriteInt64(x)` to `buffer.WriteForcedInt64(x)`. The compiler does not catch this: the code builds and writes different bytes. Readers accept any width, so the data stays readable either way, but a peer that compares bytes, or firmware that expects one form, sees the difference.

### Typeless

`TypelessObjectResolver`, `TypelessContractlessStandardResolver` and `MessagePackSerializer.Typeless` are gone. Use `GspMessagePack.CreateTypelessOptions` with the list of types that can appear in an `object` slot; a payload naming any other type fails to read. Do not use `TypelessTypeLoader.LoadAnyType()`, which loads any type a payload names and is marked obsolete.

Do not replace a `CompositeResolver` that ends in `TypelessObjectResolver` with MessagePack's `WithTypeless(...)`: that reproduces `MessagePackSerializer.Typeless`, which writes every `DateTime` as a .NET binary int64 instead of a timestamp, and so breaks the wire with MessagePack 3 peers. `CreateTypelessOptions` keeps the timestamp.

### Unions

`[Union(0, typeof(Dog))]` becomes `[UnionTag(typeof(Dog), 0)]`, with the same keys, and the base type needs `[MessagePackObject]`. The form that names a type by string is gone.

### SignalR

Replace `Microsoft.AspNetCore.SignalR.Protocols.MessagePack` with `MessagePack.SignalR` and import `MessagePack.SignalR`. Pass the options you used before, now built with `GspMessagePack`:

```csharp
builder.Services.AddSignalR().AddMessagePackProtocol(HubOptions);
```

`AddMessagePackProtocol(options => options.SerializerOptions = HubOptions)` also works, on the server and on `HubConnectionBuilder`. A hub or client that called `AddMessagePackProtocol()` with no options keeps doing so; the defaults of `MessagePack.SignalR` follow Microsoft's protocol (types without attributes as maps, enums as names, nullable annotations not enforced). `MessagePack.SignalR` targets `net10.0` and later.

### Native AOT

Common's MessagePack support works in Native AOT and trimmed applications. Use `GspMessagePack.AotOptions`, or `CreateAotOptions(...)` with your factories, which are built on `MessagePackFormatterFactory.DefaultAot`. The JIT members (`Options`, `CreateOptions`, `CreateTypelessOptions` and the matching resolver and factory methods) carry `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]`, so the trimming and AOT analyzers report a call to them. Under `DefaultAot`, a type used only as the root of a call, such as `List<Person>`, needs `[MessagePackSerializable(typeof(List<Person>))]` on a partial class. Typeless and types without attributes are not available on Native AOT.

### Trimming and AOT annotations

Common 1.x hid its own trimming and AOT warnings. Common 2.0 reports them on the members that need reflection, so a trimmed or Native AOT application now gets a warning where it calls one of these. An application that does not trim or publish for Native AOT sees no change.

- `SystemTextJsonUtils.DefaultJsonSerializerOptions`, `SystemTextJsonUtils.Persistence`, `TypedObjectConverter` and `TypeAliasRegistry.ResolveType` carry `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]`. Pass a source-generated `JsonTypeInfo<T>` to the `SystemTextJsonUtils.Persist` and `Depersist` overloads that accept one; those no longer warn.
- `Utils.RelaunchAsAdministrator` carries `[RequiresAssemblyFiles]`: in a single-file application the calling assembly has no file to relaunch.
- The `Type` receiver of `IsRecordType()` carries `[DynamicallyAccessedMembers(PublicMethods)]`, so a `Type` from an unannotated source produces a trimming warning at the call.

### Checklist

These came up while upgrading the GameshowPro libraries and applications:

- **Look beyond the main projects.** Test projects, documentation helpers, a second target framework and indirect dependencies can each still bring in Common 1.x or MessagePack 3. For example, `GameshowPro.OscBinder` 1.0.15 brings in `GameshowPro.Common.JsonNet.Windows` 1.4.10. Check every `project.assets.json` for `MessagePack/3`, and add a direct Common 2.0 reference where an indirect one would resolve an older Common.
- **Clean Blazor WebAssembly output.** An incremental build can keep the MessagePack 3 assemblies in `obj/<configuration>/<framework>/webcil` while the DLLs are correct, and the app then fails in the browser with `TypeLoadException` for `MessagePack.SourceGeneratedFormatterFactory`. Delete that folder, or rebuild, after the upgrade.
- **Check whether typeless is needed.** SignalR writes each hub argument by its run-time type, so a `TypelessObjectResolver` changes the bytes only for members declared as `object` (or an abstract type). TriggerGate, TopCAT and the FamilyFeud broker had none, and dropped typeless with byte-identical frames. Keep it, through `CreateTypelessOptions`, only where such a member exists.
- **Pin whole frames in golden tests.** Pin complete SignalR invocation frames as well as single values. Use small values for integers whose width matters, such as ticks: a large value takes the full width in either form and hides a `WriteInt64`/`WriteForcedInt64` mistake.
- **Match constructor parameters to members.** The source generator binds a `[SerializationConstructor]` parameter to the member of the same name (ignoring case). Rename a parameter that does not match; the wire is unchanged.
- **Read the analyzer findings carefully.** `MsgPack111` reports gaps in the keys: do not renumber retired keys to close them, since earlier readers expect the old positions; suppress it with a comment. `MsgPack110` rejects `[IgnoreMember]` on static members, which are never serialized anyway. `AllowPrivate` needs the containing type to be `partial`.
- **A contractless hub keeps working.** Hub options that were contractless become `new MessagePackSerializerOptions(GspMessagePack.CreateLenientResolver(GspMessagePack.CreateFactory().WithContractless()))`.
- **Plan the .NET 11 runtime.** Common 2.0 targets .NET 11 only, so an application coming from Common 1.4 or earlier also moves to .NET 11 and needs that runtime where it is deployed. Update the runtime dependencies of installers and Chocolatey packages too.
- **Libraries can default to the AOT chain.** A library that serializes only its own `[MessagePackObject]` contracts can default to `GspMessagePack.AotOptions` and stay AOT-friendly, as EngineIpc 0.4 does. A caller that needs run-time formatter creation passes `GspMessagePack.Options`.

## 1.7

`GameshowPro.Common.Windows` moves to MahApps.Metro 3.0.0 and ControlzEx 7.0.4. The cross-platform packages are unaffected.

### Merged XAML dictionaries

MahApps.Metro 3 no longer ships individual style dictionaries such as `Styles/Controls.FlatButton.xaml`. Replace the individual dictionary and the separate controls and fonts dictionaries with `MahAppsHost.xaml`, then load your theme after it.

Before upgrading, the merged dictionaries might look like this.

```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Controls.xaml" />
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Fonts.xaml" />
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Controls.FlatButton.xaml" />
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Themes/Light.Blue.xaml" />
</ResourceDictionary.MergedDictionaries>
```

If your application gets Common only through another package, it stays on the Common version that package declares and on MahApps.Metro 2.4.11. Keep the `Controls.FlatButton.xaml` line until that package is updated or your application references `GameshowPro.Common.Windows` 1.7 directly.

Make the following change when you upgrade to 1.7, because the flat button style is now included in `Styles/Controls.xaml`.

```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="pack://application:,,,/GameshowPro.Common;component/View/MahAppsHost.xaml" />
    <ResourceDictionary Source="pack://application:,,,/MahApps.Metro;component/Styles/Themes/Light.Blue.xaml" />
</ResourceDictionary.MergedDictionaries>
```

A reference to the removed dictionary can cause `IOException: Cannot locate resource 'styles/controls.flatbutton.xaml'` at startup. The Windows package reports `GSPCOMMON001` at build time when it finds a removed dictionary URI in a WPF `Page` or `ApplicationDefinition` item.

### Build check

The check comes from the NuGet package and only scans those XAML items. It reads the XAML text, so it also reports a merge inside an XML comment. A project reference to Common and URIs in C# test strings are outside its scope. Set `GameshowProCommonSkipMahAppsDictionaryCheck` to `true` in the consuming project to skip the check.

### ControlzEx dependency

If a project directly references ControlzEx below 7.0.4 alongside Common 1.7, restore fails with `NU1605`. Remove the direct reference if it is unnecessary or raise it to at least 7.0.4.

An older dependency declared by another package does not cause the same failure. `GameshowPro.Mdns.Windows` 1.1.4 declares ControlzEx 5.0.2, and NuGet resolves 7.0.4 without a warning. If restore does report `NU1605` or `NU1608`, try a direct reference to ControlzEx 7.0.4.

### Libraries that ship compiled XAML

The application's build check cannot inspect compiled XAML. Update removed dictionary references in the library and rebuild it before upgrading the application.

`GameshowPro.Soundling.Client.Wpf` 0.5.5 and earlier merge `Styles/Controls.TextBox.xaml` in the `EditableLabel` theme dictionary. The application starts, then throws `IOException` when it opens the first Soundling sound panel. If your application uses Soundling, upgrade to a Soundling release built for Common 1.7 before taking Common 1.7.

### Custom control default styles

A custom control's default style is the one in `Themes/Generic.xaml` or in a dictionary merged there. It must not be based on a MahApps style that sets `OverridesDefaultStyle`, because WPF rejects that setter in a default style, including one inherited through `BasedOn`. The project builds and passes the build check, then every instance of the control throws at run time:

```text
InvalidOperationException: Cannot set OverridesDefaultStyle property in the default Style.
```

When the control is created from XAML, this is the inner exception of a `XamlParseException`.

MahApps.Metro 3.0.0 adds the setter to `MahApps.Styles.TextBox`, `MahApps.Styles.RichTextBox`, `MahApps.Styles.CalendarButton`, `MahApps.Styles.CalendarDayButton`, and the styles based on them. A default style based on one of these worked with 2.4.11 and fails now, so replacing a merge of `Styles/Controls.TextBox.xaml` with `Styles/Controls.xaml` is not enough for such a control. The MahApps `CheckBox`, `RadioButton`, `ListView`, `ContextMenu`, `ScrollBar`, and `ToolBar` styles already set it in 2.4.11. `MahApps.Styles.Button` does not set it.

Remove `BasedOn` from the default style and set what the control needs in the style itself, with `DynamicResource` for MahApps resources so that no merged dictionary is needed:

```xml
<Style TargetType="{x:Type local:MyTextBox}">
    <Setter Property="Background" Value="{DynamicResource MahApps.Brushes.Control.Background}" />
    <Setter Property="BorderBrush" Value="{DynamicResource MahApps.Brushes.TextBox.Border}" />
    <Setter Property="CaretBrush" Value="{DynamicResource MahApps.Brushes.Text}" />
    <Setter Property="SelectionBrush" Value="{DynamicResource MahApps.Brushes.Highlight}" />
    <Setter Property="ContextMenu" Value="{DynamicResource MahApps.TextBox.ContextMenu}" />
    <Setter Property="Validation.ErrorTemplate" Value="{DynamicResource MahApps.Templates.ValidationError}" />
    <Setter Property="Template">
        <!-- The control's own template. -->
    </Setter>
</Style>
```

The style must set `Template` if it took the template from the MahApps style. A control with its own default style key and no `Template` setter has no template and draws nothing.

This applies only to default styles. An implicit style in application resources, or a style applied with `Style=`, can still be based on these MahApps styles.

### Kiosk windows

If you use `SetAsKiosk` directly or through `AppBase`, no kiosk changes are needed. If you manage kiosk chrome yourself, set `WindowStyle` to `None`, set both `GlowColor` and `NonActiveGlowColor` to `null`, set `ResizeMode` to `NoResize`, and set `Padding` to zero. Hiding the title bar alone leaves the native frame and glow in MahApps.Metro 3.

Set these values locally because a theme change can override `SetCurrentValue` and bring back the glow. Set `UseNativeCaptionButtons` to `false` to prevent top padding when maximized.

### Normal windows

Window bounds now include the invisible native resize frame. At 100% scaling, a window of the same size shows about 8 fewer pixels on the left, right, and bottom, so restored windows may appear slightly shifted.

The default `BorderThickness` changes from 1 to 0, and Windows 11 rounds the corners. Neither change requires an application update.

### MahApps.Metro API changes

- `IgnoreTaskbarOnMaximize`, `KeepBorderOnMaximize`, `ResizeBorderThickness`, `ShowMinButton`, and `ShowMaxRestoreButton` moved from `MetroWindow` to `ControlzEx.WindowChromeWindow`. Existing XAML and C# usage is unaffected. The default `MetroWindow.WindowStyle` changed from `None` to `SingleBorderWindow`.
- `NumericUpDown` members moved to `NumericUpDownBase` and `NumericUpDownBase<T>`. Template part names are unchanged, and `NumericUpDown.ChangeValueOnTextChanged` was removed.
- `ShowDialogExternally` and `ShowModalDialogExternally` were removed. `IDialogCoordinator` gained members that its implementers must add.
- `TextBoxHelper.IsWaitingForData`, `TextBoxHelper.TextButton`, `TextBoxHelper.IsClearTextButtonBehaviorEnabled`, and `FlyoutTheme.Accent` were removed. `RangeSlider.MinRangeWidth` and the `Utils` class are obsolete.
- `IsNullConverter.Instance` changed from a property to a field, and `{x:Static}` still resolves it. The `BindableResourceBehavior`, `BorderlessWindowBehavior`, `WinApiHelper`, and `MetroTabItemCloseButtonWidthConverter` types were removed.
- The `MahApps.Styles.Button.MetroSquare`, `MahApps.Styles.Button.MetroSquare.Accent`, `MahApps.Styles.ContentControl.PathIcon`, `MahApps.Styles.TextBox.Button`, `MahApps.Styles.PasswordBox.Button`, `MahApps.Styles.PasswordBox.Button.Revealed`, and `MahApps.Styles.RichTextBox.Button` style keys were removed.
- `GlowBrush` and `NonActiveGlowBrush` were removed. Use the nullable `Color` properties `GlowColor` and `NonActiveGlowColor` on `ControlzEx.WindowChromeWindow`.
- `TryToBeFlickerFree` and `UseNoneWindowStyle` were removed.
- `ClipBorder` and `ControlsHelper.FocusBorderThickness` are obsolete.
- Dialog titles now accept `object`.
- MahApps.Metro 3.0.0 targets .NET Framework 4.6.2, .NET 6, and .NET 8 only.

See the [MahApps.Metro 3.0.0 release notes](https://github.com/MahApps/MahApps.Metro/releases/tag/3.0.0) for additional changes.
