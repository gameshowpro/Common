namespace GameshowPro.Common;

public class Persistence : IPersistence
{
    internal Persistence() { }
    /// <summary>
    /// Loads an object from a JSON file using System.Text.Json.
    /// </summary>
    /// <typeparam name="T">The target type to load.</typeparam>
    /// <param name="path">Source file path.</param>
    /// <param name="rethrowDeserializationExceptions">If true, rethrows deserialization exceptions; otherwise logs and returns default.</param>
    /// <param name="renameFailedFiles">If true, renames unreadable files before returning default.</param>
    /// <param name="logger">Optional logger for diagnostics.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <returns>The deserialized instance, or null when deserialization failed.</returns>
    /// <remarks>Docs added by AI.</remarks>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Instances are only obtained through SystemTextJsonUtils.Persistence, whose getter is annotated.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Instances are only obtained through SystemTextJsonUtils.Persistence, whose getter is annotated.")]
    public async Task<T?> Depersist<T>(string? path, bool rethrowDeserializationExceptions, bool renameFailedFiles, ILogger? logger, CancellationToken? cancellationToken) where T : new()
        => await SystemTextJsonUtils.Depersist<T>(path, rethrowDeserializationExceptions, renameFailedFiles, null, logger, cancellationToken);

    /// <summary>
    /// Persists an object to a file path using System.Text.Json.
    /// </summary>
    /// <typeparam name="T">The type of the object to persist.</typeparam>
    /// <param name="obj">The object instance to persist.</param>
    /// <param name="path">Destination file path; if null, nothing is written.</param>
    /// <param name="logger">Optional logger for diagnostics.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <remarks>Docs added by AI.</remarks>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Instances are only obtained through SystemTextJsonUtils.Persistence, whose getter is annotated.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Instances are only obtained through SystemTextJsonUtils.Persistence, whose getter is annotated.")]
    public Task Persist<T>(T obj, string? path, ILogger? logger, CancellationToken? cancellationToken)
        => SystemTextJsonUtils.Persist(obj, path, null, logger, cancellationToken);
}

public static partial class SystemTextJsonUtils
{
    /// <summary>
    /// The default <see cref="JsonSerializerOptions"/> used for serialization and deserialization. This can also be used as the basis of custom options.
    /// </summary>
    /// <remarks>
    /// These options use reflection-based converters. To avoid the trimming and Native AOT warnings, pass a source-generated
    /// <see cref="JsonTypeInfo{T}"/> to the overloads that accept one, rather than using these options.
    /// </remarks>
    public static JsonSerializerOptions DefaultJsonSerializerOptions
    {
        [RequiresUnreferencedCode("The default options use reflection-based converters. Pass a source-generated JsonTypeInfo to the overloads that accept one instead.")]
        [RequiresDynamicCode("The default options use converters that construct types at run time. Pass a source-generated JsonTypeInfo to the overloads that accept one instead.")]
        get => s_defaultJsonSerializerOptions.Value;
    }

    // Created on first use so that the type's static initialization does not touch the reflection-based converters.
    // A method group is used because a lambda would not carry the Requires* annotations.
    private static readonly Lazy<JsonSerializerOptions> s_defaultJsonSerializerOptions = new(CreateDefaultOptionsUnannotated);

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Only reached through DefaultJsonSerializerOptions, whose getter is annotated.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Only reached through DefaultJsonSerializerOptions, whose getter is annotated.")]
    private static JsonSerializerOptions CreateDefaultOptionsUnannotated()
    {
        JsonSerializerOptions options = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            WriteIndented = true,
            TypeInfoResolver = new OptInResolver<DataMemberAttribute>()
        };
        options.Converters.Add(new FlexibleJsonConstructorConverterFactory());
        options.Converters.Add(new TypedObjectConverter());
        options.Converters.Add(new JsonConverters.TypeConverter());
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new IpAddressConverter());
        return options;
    }

    /// <summary>
    /// Deserialize a JSON file to an object of type T. If unsuccessful, return null.
    /// </summary>
    /// <typeparam name="T">The type of object to deserialize</typeparam>
    /// <param name="path">The path to the JSON file to be deserialized</param>
    /// <param name="rethrowDeserializationExceptions">If true, exceptions encountered during the deserialization process will be rethrown</param>
    /// <param name="renameFailedFiles">If true and the specified file cannot be successfully deserialized, it will be renamed to allow later recreation</param>
    /// <param name="jsonSerializerOptions">Optional custom <see cref="JsonSerializerOptions"/>; if null, <see cref="DefaultJsonSerializerOptions"/> is used.</param>
    /// <param name="logger">An optional logger to receive log messages generated by the deserialization process</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <remarks>Docs added by AI.</remarks>
    [RequiresUnreferencedCode("JSON deserialization can require reflective metadata for runtime types.")]
    [RequiresDynamicCode("JSON deserialization can require runtime-generated metadata for runtime types.")]
    public static async Task<T?> Depersist<T>(string? path, bool rethrowDeserializationExceptions, bool renameFailedFiles, JsonSerializerOptions? jsonSerializerOptions, ILogger? logger, CancellationToken? cancellationToken)
    {
        T? obj = default;
        if (path is not null && File.Exists(path))
        {
            bool renameBroken = false;
            // The stream is scoped so that it is closed before the broken file is renamed.
            await using (FileStream fileStream = File.OpenRead(path))
            {
                try
                {
                    obj = await Depersist<T>(fileStream, jsonSerializerOptions, cancellationToken);
                    logger?.LogDeserializedFromPath(path);
                }
                catch (Exception ex)
                {
                    logger?.LogDeserializingPathFailed(ex, path);
                    renameBroken = renameFailedFiles;
                    if (rethrowDeserializationExceptions)
                    {
                        throw new JsonException($"Exception while deserializing {path}", ex);
                    }
                }
            }

            if (renameBroken)
            {
                RenameBrokenFile(path, logger);
            }
        }
        return obj;
    }

    /// <summary>
    /// Deserialize a JSON text stream to an object of type T. If unsuccessful, throws exception. Never returns null.
    /// </summary>
    /// <typeparam name="T">The type of object to deserialize</typeparam>
    /// <param name="stream">The path to the JSON file to be deserialized</param>
    /// <param name="jsonSerializerOptions">Custom <see cref="JsonSerializerOptions"/>. If not supplied <see cref="DefaultJsonSerializerOptions"/> is used.</param>
    /// <param name="logger">An optional logger to receive log messages generated by the deserialization process</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <exception cref="JsonException">Thrown if deserialization fails or returns null</exception>
    /// <remarks>Docs added by AI.</remarks>
    [RequiresUnreferencedCode("JSON deserialization can require reflective metadata for runtime types.")]
    [RequiresDynamicCode("JSON deserialization can require runtime-generated metadata for runtime types.")]
    public static async Task<T> Depersist<T>(Stream stream, JsonSerializerOptions? jsonSerializerOptions, ILogger? logger, CancellationToken? cancellationToken)
    {
        T? obj;
        try
        {
            obj = await Depersist<T>(stream, jsonSerializerOptions, cancellationToken);
            logger?.LogDeserializedFromStream();
        }
        catch (Exception ex)
        {
            logger?.LogDeserializingStreamFailed(ex);
            throw new JsonException("Exception while deserializing stream", ex);
        }
        if (obj is null)
        {
            logger?.LogDeserializedStreamNull();
            throw new JsonException("Deserialization from stream returned null");
        }
        return obj;
    }

    [RequiresUnreferencedCode("JSON deserialization can require reflective metadata for runtime types.")]
    [RequiresDynamicCode("JSON deserialization can require runtime-generated metadata for runtime types.")]
    private static async Task<T?> Depersist<T>(Stream stream, JsonSerializerOptions? jsonSerializerOptions, CancellationToken? cancellationToken)
        => await JsonSerializer.DeserializeAsync<T>(stream, jsonSerializerOptions ?? DefaultJsonSerializerOptions, cancellationToken ?? default);

    public static async Task<T?> Depersist<T>(Stream stream, JsonTypeInfo<T> jsonTypeInfo, CancellationToken? cancellationToken)
        => await JsonSerializer.DeserializeAsync(stream, jsonTypeInfo, cancellationToken ?? default);

    /// <summary>
    /// Deserialize a JSON file to an object of type T. If unsuccessful, create a new object using the supplied factory.
    /// </summary>
    /// <typeparam name="T">The type of object to deserialize</typeparam>
    /// <param name="path">The path to the JSON file to be deserialized</param>
    /// <param name="factory">A factory method to create a new object if deserialization fails</param>
    /// <param name="rethrowDeserializationExceptions">If true, exceptions encountered during the deserialization process will be rethrown</param>
    /// <param name="renameFailedFiles">If true and the specified file cannot be successfully deserialized, it will be renamed to allow later recreation</param>
    /// <param name="jsonSerializerOptions">Optional custom <see cref="JsonSerializerOptions"/>; if null, <see cref="DefaultJsonSerializerOptions"/> is used.</param>
    /// <param name="logger">An optional logger to receive log messages generated by the deserialization process</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <remarks>Docs added by AI.</remarks>
    [RequiresUnreferencedCode("JSON deserialization can require reflective metadata for runtime types.")]
    [RequiresDynamicCode("JSON deserialization can require runtime-generated metadata for runtime types.")]
    public static async Task<T> Depersist<T>(string? path, Func<T> factory, bool rethrowDeserializationExceptions, bool renameFailedFiles, JsonSerializerOptions? jsonSerializerOptions, ILogger? logger, CancellationToken? cancellationToken)
    {
        T? obj = await Depersist<T>(path, rethrowDeserializationExceptions, renameFailedFiles, jsonSerializerOptions, logger, cancellationToken);
        if (obj is null)
        {
            obj = factory();
            logger?.LogCreatedNewObject(path);
        }
        return obj;
    }

    /// <summary>
    /// Persist any type to a JSON file.
    /// </summary>
    /// <typeparam name="T">The type of object to be persisted.</typeparam>
    /// <param name="obj">Object to be persisted.</param>
    /// <param name="path">Path to the JSON file.</param>
    /// <param name="jsonSerializerOptions">Optional custom <see cref="JsonSerializerOptions"/>; if null, <see cref="DefaultJsonSerializerOptions"/> is used.</param>
    /// <param name="logger">Optional logger for diagnostics.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <remarks>Docs added by AI.</remarks>
    [RequiresUnreferencedCode("JSON serialization can require reflective metadata for runtime types.")]
    [RequiresDynamicCode("JSON serialization can require runtime-generated metadata for runtime types.")]
    public static async Task Persist<T>(T obj, string? path, JsonSerializerOptions? jsonSerializerOptions, ILogger? logger, CancellationToken? cancellationToken)
    {
        if (obj is null || path is null)
        {
            return;
        }
        if (!EnsureDirectory(path))
        {
            logger?.LogDirectoryUnavailable(path);
            return;
        }

        string tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (FileStream fileStream = new(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await Persist(obj, fileStream, jsonSerializerOptions, cancellationToken);
                await fileStream.FlushAsync(cancellationToken ?? default);
            }

            if (File.Exists(path))
            {
                File.Replace(tempPath, path, null);
            }
            else
            {
                File.Move(tempPath, path);
            }
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    /// <summary>
    /// Persist any type to a JSON text stream.
    /// </summary>
    /// <typeparam name="T">The type of object to be persisted.</typeparam>
    /// <param name="obj">Object to be persisted.</param>
    /// <param name="stream">Stream to receive the JSON text.</param>
    /// <param name="jsonSerializerOptions">Optional custom <see cref="JsonSerializerOptions"/>; if null, <see cref="DefaultJsonSerializerOptions"/> is used.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <remarks>Docs added by AI.</remarks>
    [RequiresUnreferencedCode("JSON serialization can require reflective metadata for runtime types.")]
    [RequiresDynamicCode("JSON serialization can require runtime-generated metadata for runtime types.")]
    public static async Task Persist<T>(T obj, Stream stream, JsonSerializerOptions? jsonSerializerOptions, CancellationToken? cancellationToken)
        => await JsonSerializer.SerializeAsync(stream, obj, jsonSerializerOptions ?? DefaultJsonSerializerOptions, cancellationToken ?? default);

    public static async Task Persist<T>(T obj, Stream stream, JsonTypeInfo<T> jsonTypeInfo, CancellationToken? cancellationToken)
        => await JsonSerializer.SerializeAsync(stream, obj, jsonTypeInfo, cancellationToken ?? default);

    private static readonly Persistence s_persistence = new();

    /// <summary>
    /// A System.Text.Json implementation of <see cref="IPersistence"/> that uses <see cref="DefaultJsonSerializerOptions"/>.
    /// </summary>
    public static Persistence Persistence
    {
        [RequiresUnreferencedCode("The returned object serializes with reflection-based converters. Use the overloads that accept a source-generated JsonTypeInfo instead.")]
        [RequiresDynamicCode("The returned object serializes with converters that construct types at run time. Use the overloads that accept a source-generated JsonTypeInfo instead.")]
        get => s_persistence;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Successfully deserialized from {path}")]
    private static partial void LogDeserializedFromPath(this ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Error, Message = "Exception while deserializing {path}")]
    private static partial void LogDeserializingPathFailed(this ILogger logger, Exception ex, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Successfully deserialized from stream")]
    private static partial void LogDeserializedFromStream(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Exception while deserializing stream")]
    private static partial void LogDeserializingStreamFailed(this ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Deserialization from stream returned null")]
    private static partial void LogDeserializedStreamNull(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created new object because nothing could be deserialized from {path}")]
    private static partial void LogCreatedNewObject(this ILogger logger, string? path);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to find or create directory for {path}")]
    private static partial void LogDirectoryUnavailable(this ILogger logger, string path);
}
