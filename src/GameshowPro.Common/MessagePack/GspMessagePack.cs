namespace GameshowPro.Common.MessagePack;

/// <summary>
/// Builds the MessagePack options that GameshowPro processes exchange data with.
/// </summary>
/// <remarks>
/// <para>
/// Every chain built here is, in order: the application's factories, <see cref="BclFormatterFactory"/>, then MessagePack's default
/// chain (<see cref="MessagePackFormatterFactory.Default"/>, or <see cref="MessagePackFormatterFactory.DefaultAot"/> for the AOT
/// variants). The first factory that serves a type wins, so an application factory can override any of Common's formatters.
/// </para>
/// <para>
/// The resolvers are lenient in the way MessagePack 3 was: <see cref="MessagePackFormatterResolver.ValidateNullableAnnotations"/>
/// and <see cref="MessagePackFormatterResolver.ValidateRequiredMembers"/> are off, because a peer built on MessagePack 3 can send
/// nil in a member declared non-nullable, or omit a member that MessagePack 4 would treat as required.
/// </para>
/// <para>
/// A resolver creates and caches formatters, so build options once and keep them (in a static field, or a singleton service);
/// do not build them per call. Deriving options with <c>with { ... }</c> shares the resolver and is cheap.
/// </para>
/// </remarks>
public static class GspMessagePack
{
    private const string JitMessage =
        "Uses MessagePack's default chain, which creates formatters through reflection and MakeGenericType at run time. " +
        "In trimmed or Native AOT applications use the AOT variant (GspMessagePack.AotOptions, CreateAotOptions or CreateAotResolver).";

    private const string TypelessMessage =
        "Typeless serialization loads the types that payloads name and creates their formatters through reflection. " +
        "It is not available in trimmed or Native AOT applications.";

    /// <summary>Lenient options over Common's formatters and MessagePack's default chain, for processes without formatters of their own.</summary>
    /// <remarks>Created on first use and shared. Equivalent to <see cref="CreateOptions(MessagePackFormatterFactory[])"/> with no application factories.</remarks>
    public static MessagePackSerializerOptions Options
    {
        [RequiresUnreferencedCode(JitMessage)]
        [RequiresDynamicCode(JitMessage)]
        get => JitDefaults.Options;
    }

    /// <summary>The Native AOT counterpart of <see cref="Options"/>, over <see cref="MessagePackFormatterFactory.DefaultAot"/>.</summary>
    public static MessagePackSerializerOptions AotOptions { get; } = CreateAotOptions();

    /// <summary>Creates the chain: <paramref name="appFactories"/>, <see cref="BclFormatterFactory"/>, <see cref="MessagePackFormatterFactory.Default"/>.</summary>
    /// <remarks>For composing further, for example with <see cref="MessagePackFormatterFactory.WithContractless(bool)"/>; pass the result to <see cref="CreateLenientResolver(MessagePackFormatterFactory)"/>.</remarks>
    [RequiresUnreferencedCode(JitMessage)]
    [RequiresDynamicCode(JitMessage)]
    public static MessagePackFormatterFactory CreateFactory(params MessagePackFormatterFactory[] appFactories)
        => MessagePackFormatterFactory.Combine([.. appFactories, BclFormatterFactory.Instance, MessagePackFormatterFactory.Default]);

    /// <summary>Creates the chain: <paramref name="appFactories"/>, <see cref="BclFormatterFactory"/>, <see cref="MessagePackFormatterFactory.DefaultAot"/>.</summary>
    public static MessagePackFormatterFactory CreateAotFactory(params MessagePackFormatterFactory[] appFactories)
        => MessagePackFormatterFactory.Combine([.. appFactories, BclFormatterFactory.Instance, MessagePackFormatterFactory.DefaultAot]);

    /// <summary>Creates a resolver over <paramref name="chain"/> with nullable-annotation and required-member validation off (see the class remarks).</summary>
    /// <remarks>For a chain composed by the caller. The other methods of this class build their resolvers with it.</remarks>
    public static MessagePackFormatterResolver CreateLenientResolver(MessagePackFormatterFactory chain)
        => new(chain)
        {
            ValidateNullableAnnotations = false,
            ValidateRequiredMembers = false,
        };

    /// <summary>Creates a lenient resolver over <paramref name="appFactories"/>, <see cref="BclFormatterFactory"/> and <see cref="MessagePackFormatterFactory.Default"/>.</summary>
    [RequiresUnreferencedCode(JitMessage)]
    [RequiresDynamicCode(JitMessage)]
    public static MessagePackFormatterResolver CreateResolver(params MessagePackFormatterFactory[] appFactories)
        => CreateLenientResolver(CreateFactory(appFactories));

    /// <summary>Creates a lenient resolver over <paramref name="appFactories"/>, <see cref="BclFormatterFactory"/> and <see cref="MessagePackFormatterFactory.DefaultAot"/>.</summary>
    public static MessagePackFormatterResolver CreateAotResolver(params MessagePackFormatterFactory[] appFactories)
        => CreateLenientResolver(CreateAotFactory(appFactories));

    /// <summary>Creates options over <see cref="CreateResolver(MessagePackFormatterFactory[])"/>.</summary>
    [RequiresUnreferencedCode(JitMessage)]
    [RequiresDynamicCode(JitMessage)]
    public static MessagePackSerializerOptions CreateOptions(params MessagePackFormatterFactory[] appFactories)
        => new(CreateResolver(appFactories));

    /// <summary>Creates options over <see cref="CreateAotResolver(MessagePackFormatterFactory[])"/>.</summary>
    public static MessagePackSerializerOptions CreateAotOptions(params MessagePackFormatterFactory[] appFactories)
        => new(CreateAotResolver(appFactories));

    /// <summary>
    /// Creates lenient options in which an <see cref="object"/> slot carries the .NET type name of its value (typeless), reading
    /// only the types in <paramref name="allowedTypes"/>. The chain is: typeless <see cref="object"/>, <paramref name="appFactories"/>,
    /// <see cref="BclFormatterFactory"/>, <see cref="MessagePackFormatterFactory.Default"/>.
    /// </summary>
    /// <param name="allowedTypes">
    /// Every type that can appear in an <see cref="object"/> slot. Everything except <see cref="bool"/>, the integer types,
    /// <see cref="float"/>, <see cref="double"/>, <see cref="string"/> and <see cref="byte"/>[] is written with its type name and
    /// must be listed, including <see cref="DateTime"/>, <see cref="Guid"/>, enums and collection types.
    /// </param>
    /// <param name="appFactories">The application's factories, ahead of Common's.</param>
    /// <remarks>
    /// Wire-compatible with the MessagePack 3 composition <c>CompositeResolver.Create(appResolvers..., TypelessObjectResolver.Instance)</c>:
    /// only <see cref="object"/> slots change, and <see cref="DateTime"/> keeps the standard timestamp form. It is not
    /// <see cref="MessagePackFormatterFactory.WithTypeless(TypelessTypeLoader, bool)"/>, which reproduces
    /// <c>MessagePackSerializer.Typeless</c> instead and writes every <see cref="DateTime"/> in .NET's binary form.
    /// </remarks>
    [RequiresUnreferencedCode(TypelessMessage)]
    [RequiresDynamicCode(TypelessMessage)]
    public static MessagePackSerializerOptions CreateTypelessOptions(Type[] allowedTypes, params MessagePackFormatterFactory[] appFactories)
        => CreateTypelessOptions(TypelessTypeLoader.AllowedTypes(allowedTypes), appFactories);

    /// <summary>
    /// Creates lenient typeless options, as <see cref="CreateTypelessOptions(Type[], MessagePackFormatterFactory[])"/>, with a type
    /// loader of the caller's, for example <see cref="TypelessTypeLoader.Create(Func{string, Type?})"/> to read a renamed type.
    /// </summary>
    /// <remarks>Do not pass <see cref="TypelessTypeLoader.LoadAnyType(bool)"/>: it loads any type a payload names.</remarks>
    [RequiresUnreferencedCode(TypelessMessage)]
    [RequiresDynamicCode(TypelessMessage)]
    public static MessagePackSerializerOptions CreateTypelessOptions(TypelessTypeLoader typeLoader, params MessagePackFormatterFactory[] appFactories)
        => new(CreateLenientResolver(MessagePackFormatterFactory.Combine(
            [new TypelessFormatterFactory(typeLoader, omitAssemblyVersion: false), .. appFactories, BclFormatterFactory.Instance, MessagePackFormatterFactory.Default])));

    /// <summary>Holds <see cref="Options"/>, so that it is created on first use and not by the type initializer of <see cref="GspMessagePack"/>.</summary>
    [RequiresUnreferencedCode(JitMessage)]
    [RequiresDynamicCode(JitMessage)]
    private static class JitDefaults
    {
        public static readonly MessagePackSerializerOptions Options = CreateOptions();
    }
}
