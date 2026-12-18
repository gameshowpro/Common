namespace GameshowPro.Common.Test;

#if WPF
// The Windows configurations target a Windows-only TFM, so every test class is platform-specific (MSTEST0084).
[OSCondition(OperatingSystems.Windows)]
#endif
[TestClass]
public class TestMessagePackResolvers
{
    /// <summary>The JIT and the Native AOT options of <see cref="GspMessagePack"/>.</summary>
    private static IEnumerable<MessagePackSerializerOptions> AllOptions => [GspMessagePack.Options, GspMessagePack.AotOptions];

    [TestMethod]
    public void BclFormatterFactory_ShouldRoundTrip_IPAddressAsBinary()
    {
        foreach (MessagePackSerializerOptions options in AllOptions)
        {
            IPAddress value = IPAddress.Parse("2001:db8::1");
            byte[] bytes = MessagePackSerializer.Serialize(value, options);
            IPAddress? result = MessagePackSerializer.Deserialize<IPAddress>(bytes, options);

            Assert.AreEqual(value, result);
            Assert.IsGreaterThanOrEqualTo(18, bytes.Length);
            Assert.DoesNotContain(static b => b is ((byte)'.') or ((byte)':'), bytes);
        }
    }

    [TestMethod]
    public void BclFormatterFactory_ShouldRoundTrip_IPEndPoint()
    {
        foreach (MessagePackSerializerOptions options in AllOptions)
        {
            IPEndPoint value = new(IPAddress.Parse("127.0.0.1"), 5678);
            byte[] bytes = MessagePackSerializer.Serialize(value, options);
            IPEndPoint? result = MessagePackSerializer.Deserialize<IPEndPoint>(bytes, options);

            Assert.IsNotNull(result);
            Assert.AreEqual(value.Address, result.Address);
            Assert.AreEqual(value.Port, result.Port);
        }
    }

    [TestMethod]
    public void AppFactory_ShouldOverrideCommonFormatter()
    {
        foreach (MessagePackSerializerOptions options in new[] { GspMessagePack.CreateOptions(new StringIPAddressFormatterFactory()), GspMessagePack.CreateAotOptions(new StringIPAddressFormatterFactory()) })
        {
            IPAddress value = IPAddress.Parse("10.20.30.40");
            byte[] bytes = MessagePackSerializer.Serialize(value, options);
            IPAddress? result = MessagePackSerializer.Deserialize<IPAddress>(bytes, options);

            Assert.AreEqual(value, result);
            Assert.IsTrue(bytes[0] is >= 0xA0 and <= 0xDB, "Written as a string by the application's formatter, not as binary by Common's.");
        }
    }

    [TestMethod]
    public void BclFormatterFactory_AsMemberAttribute_ShouldWriteBinaryWithoutCommonOptions()
    {
        foreach (MessagePackSerializerOptions options in new[] { MessagePackSerializerOptions.Default, MessagePackSerializerOptions.DefaultAot })
        {
            AddressHolder value = new() { Address = IPAddress.Parse("192.168.1.20") };
            byte[] bytes = MessagePackSerializer.Serialize(value, options);

            Assert.AreEqual("91C404C0A80114", Convert.ToHexString(bytes));
            Assert.AreEqual(value.Address, MessagePackSerializer.Deserialize<AddressHolder>(bytes, options)?.Address);
        }
    }

    [TestMethod]
    public void BclFormatterFactory_ShouldRoundTrip_JsonBridgeTypes()
    {
        foreach (MessagePackSerializerOptions options in AllOptions)
        {
            JsonObject jsonObject = new()
            {
                ["name"] = "alpha",
                ["values"] = new JsonArray(1, 2, 3),
                ["enabled"] = true
            };

            byte[] nodeBytes = MessagePackSerializer.Serialize<JsonNode?>(jsonObject, options);
            JsonNode? nodeResult = MessagePackSerializer.Deserialize<JsonNode?>(nodeBytes, options);
            Assert.IsNotNull(nodeResult);
            Assert.AreEqual("alpha", nodeResult!["name"]!.GetValue<string>());

            byte[] objectBytes = MessagePackSerializer.Serialize(jsonObject, options);
            JsonObject? objectResult = MessagePackSerializer.Deserialize<JsonObject?>(objectBytes, options);
            Assert.IsNotNull(objectResult);
            Assert.AreEqual(3, objectResult!["values"]!.AsArray().Count);

            using JsonDocument document = JsonDocument.Parse("{\"kind\":\"doc\",\"n\":7}");
            byte[] documentBytes = MessagePackSerializer.Serialize(document, options);
            using JsonDocument? documentResult = MessagePackSerializer.Deserialize<JsonDocument?>(documentBytes, options);
            Assert.IsNotNull(documentResult);
            Assert.AreEqual("doc", documentResult!.RootElement.GetProperty("kind").GetString());

            JsonElement element = document.RootElement;
            byte[] elementBytes = MessagePackSerializer.Serialize<JsonElement?>(element, options);
            JsonElement? elementResult = MessagePackSerializer.Deserialize<JsonElement?>(elementBytes, options);
            Assert.IsNotNull(elementResult);
            Assert.AreEqual(7, elementResult!.Value.GetProperty("n").GetInt32());
        }
    }

    [TestMethod]
    public void BclFormatterFactory_ShouldRoundTrip_AssemblyName_AndExceptionDto()
    {
        foreach (MessagePackSerializerOptions options in AllOptions)
        {
            AssemblyName assemblyName = typeof(TestMessagePackResolvers).Assembly.GetName();
            byte[] assemblyBytes = MessagePackSerializer.Serialize(assemblyName, options);
            AssemblyName? assemblyResult = MessagePackSerializer.Deserialize<AssemblyName?>(assemblyBytes, options);
            Assert.IsNotNull(assemblyResult);
            Assert.AreEqual(assemblyName.Name, assemblyResult.Name);

            Exception source = new InvalidOperationException("Top level", new ArgumentException("Inner error"));
            byte[] exceptionBytes = MessagePackSerializer.Serialize<Exception?>(source, options);
            Exception? exceptionResult = MessagePackSerializer.Deserialize<Exception?>(exceptionBytes, options);
            Assert.IsNotNull(exceptionResult);
            Assert.AreEqual("Top level", exceptionResult.Message);
            _ = Assert.IsInstanceOfType<ExceptionFormatter.FormattedException>(exceptionResult);
            Assert.IsNotNull(exceptionResult.InnerException);
            Assert.AreEqual("Inner error", exceptionResult.InnerException.Message);
        }
    }

    [TestMethod]
    public void BclFormatterFactory_ShouldSupport_NullReferenceTypeRoundTrip()
    {
        foreach (MessagePackSerializerOptions options in AllOptions)
        {
            Assert.IsNull(MessagePackSerializer.Deserialize<IPAddress?>(MessagePackSerializer.Serialize<IPAddress?>(null, options), options));
            Assert.IsNull(MessagePackSerializer.Deserialize<IPEndPoint?>(MessagePackSerializer.Serialize<IPEndPoint?>(null, options), options));
            Assert.IsNull(MessagePackSerializer.Deserialize<JsonNode?>(MessagePackSerializer.Serialize<JsonNode?>(null, options), options));
            Assert.IsNull(MessagePackSerializer.Deserialize<JsonObject?>(MessagePackSerializer.Serialize<JsonObject?>(null, options), options));
            Assert.IsNull(MessagePackSerializer.Deserialize<JsonArray?>(MessagePackSerializer.Serialize<JsonArray?>(null, options), options));
            Assert.IsNull(MessagePackSerializer.Deserialize<JsonDocument?>(MessagePackSerializer.Serialize<JsonDocument?>(null, options), options));
            Assert.IsNull(MessagePackSerializer.Deserialize<AssemblyName?>(MessagePackSerializer.Serialize<AssemblyName?>(null, options), options));
            Assert.IsNull(MessagePackSerializer.Deserialize<Exception?>(MessagePackSerializer.Serialize<Exception?>(null, options), options));
        }
    }

    [TestMethod]
    public void ModelFormatters_ShouldRoundTrip_WithMessagePackDefaultOptions()
    {
        // The model types name their formatters with [MessagePackFormatter], so they need none of Common's options.
        foreach (MessagePackSerializerOptions options in new[] { MessagePackSerializerOptions.Default, MessagePackSerializerOptions.DefaultAot })
        {
            EdgeReport edge = new(1, 5, 3, TimeSpan.FromMilliseconds(250), true, false, TimeSpan.FromSeconds(2));
            EdgeReport? edgeRoundTrip = MessagePackSerializer.Deserialize<EdgeReport?>(MessagePackSerializer.Serialize(edge, options), options);
            Assert.AreEqual(edge, edgeRoundTrip);

            LockoutReport lockout = new(1, 7, TimeSpan.FromMilliseconds(30), true);
            LockoutReport? lockoutRoundTrip = MessagePackSerializer.Deserialize<LockoutReport?>(MessagePackSerializer.Serialize(lockout, options), options);
            Assert.AreEqual(lockout, lockoutRoundTrip);

            ServiceState state = new("svc", "service-key", RemoteServiceStates.Connected, "ready", 0.5,
                new ObservableDictionary<string, ServiceState>
                {
                    ["child"] = new ServiceState("child", "child", RemoteServiceStates.Connected, "ok", 1.0)
                });
            ServiceState? stateRoundTrip = MessagePackSerializer.Deserialize<ServiceState?>(MessagePackSerializer.Serialize(state, options), options);
            Assert.IsNotNull(stateRoundTrip);
            // Key and Name differ in this fixture deliberately: a swapped wire
            // order (the pre-2026-07 Serialize bug) fails here.
            Assert.AreEqual(state.Key, stateRoundTrip.Key);
            Assert.AreEqual(state.Name, stateRoundTrip.Name);
            Assert.AreEqual(state.Progress, stateRoundTrip.Progress);
            Assert.AreEqual(state.Detail, stateRoundTrip.Detail);
            Assert.AreEqual(state.AggregateState, stateRoundTrip.AggregateState);
            Assert.AreSequenceEqual(state.Children.Keys, stateRoundTrip.Children.Keys);
        }
    }

    [TestMethod]
    public void ServiceStateFormatter_ShouldWriteAggregateStateAsUInt8_AndReadFixInt()
    {
        MessagePackSerializerOptions options = MessagePackSerializerOptions.Default;
        ServiceState state = new("svc", "service-key", RemoteServiceStates.Warning, "check", 0.5);
        byte[] bytes = MessagePackSerializer.Serialize(state, options);

        // This formatter owns the ServiceState wire contract. Wire order is
        // [Key, Name?, AggregateState, ...], and AggregateState is always the
        // 2-byte uint8 form (0xCC nn). Non-C# emitters (gsp-engine-ipc, the
        // TriggerGate ESP32 firmware) must match it byte for byte.
        int stateOffset = OffsetOfThirdElement(bytes);
        Assert.AreEqual(0xCC, bytes[stateOffset]);
        Assert.AreEqual((byte)RemoteServiceStates.Warning, bytes[stateOffset + 1]);

        // Readers stay lenient: the minimal positive-fixint form still deserializes.
        byte[] fixInt = [.. bytes[..stateOffset], bytes[stateOffset + 1], .. bytes[(stateOffset + 2)..]];
        ServiceState? fixIntRoundTrip = MessagePackSerializer.Deserialize<ServiceState?>(fixInt, options);
        Assert.IsNotNull(fixIntRoundTrip);
        Assert.AreEqual(RemoteServiceStates.Warning, fixIntRoundTrip.AggregateState);
        Assert.AreEqual(state.Key, fixIntRoundTrip.Key);
        Assert.AreEqual(state.Detail, fixIntRoundTrip.Detail);
    }

    private static int OffsetOfThirdElement(byte[] bytes)
    {
        using MessagePackReader reader = new(bytes.AsMemory());
        _ = reader.ReadArrayHeader();
        reader.Skip();
        reader.Skip();
        return (int)reader.BytesConsumed;
    }

    [TestMethod]
    public void GspMessagePack_ShouldRead_NilInNonNullableMember_AsMessagePack3Did()
    {
        // [nil, 5]: what a MessagePack 3 peer writes for a LenientItem whose Name is null despite its annotation.
        byte[] fromV3 = Convert.FromHexString("92C005");

        _ = Assert.Throws<MessagePackSerializationException>(() => MessagePackSerializer.Deserialize<LenientItem>(fromV3, MessagePackSerializerOptions.Default));
        foreach (MessagePackSerializerOptions options in AllOptions)
        {
            LenientItem? item = MessagePackSerializer.Deserialize<LenientItem>(fromV3, options);
            Assert.IsNotNull(item);
            Assert.IsNull(item.Name);
            Assert.AreEqual(5, item.Count);
            Assert.AreEqual("92C005", Convert.ToHexString(MessagePackSerializer.Serialize(item, options)));
        }
    }

    [TestMethod]
    public void GspMessagePack_ShouldRead_MissingConstructorParameter_AsMessagePack3Did()
    {
        // ["a"]: written by an older version of RequiredItem that had no Count.
        byte[] older = Convert.FromHexString("91A161");

        _ = Assert.Throws<MessagePackSerializationException>(() => MessagePackSerializer.Deserialize<RequiredItem>(older, MessagePackSerializerOptions.Default));
        foreach (MessagePackSerializerOptions options in AllOptions)
        {
            RequiredItem? item = MessagePackSerializer.Deserialize<RequiredItem>(older, options);
            Assert.AreEqual(new RequiredItem("a", 0), item);
        }
    }

    [TestMethod]
    public void GspMessagePack_Typeless_ShouldRefuseTypesOutsideTheAllowedList()
    {
        MessagePackSerializerOptions writer = GspMessagePack.CreateTypelessOptions([typeof(TriggerDefinition)]);
        MessagePackSerializerOptions reader = GspMessagePack.CreateTypelessOptions([typeof(TestMessagePackGolden.GoldenItem)]);
        TestMessagePackGolden.GoldenEnvelope value = new() { Payload = new TriggerDefinition(1, true) };
        byte[] bytes = MessagePackSerializer.Serialize(value, writer);

        Assert.AreEqual(new TriggerDefinition(1, true), MessagePackSerializer.Deserialize<TestMessagePackGolden.GoldenEnvelope>(bytes, writer)?.Payload);
        _ = Assert.Throws<MessagePackSerializationException>(() => MessagePackSerializer.Deserialize<TestMessagePackGolden.GoldenEnvelope>(bytes, reader));
    }

    [MessagePackObject]
    public class LenientItem
    {
        [Key(0)]
        public string Name { get; set; } = string.Empty;

        [Key(1)]
        public int Count { get; set; }
    }

    [MessagePackObject]
    public record RequiredItem([property: Key(0)] string Name, [property: Key(1)] int Count);

    [MessagePackObject]
    public class AddressHolder
    {
        [Key(0), MessagePackFormatter(typeof(BclFormatterFactory))]
        public IPAddress? Address { get; set; }
    }

}

/// <summary>An application factory that writes <see cref="IPAddress"/> as a string, overriding Common's binary form.</summary>
public sealed partial class StringIPAddressFormatterFactory : MessagePackFormatterFactory
{
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
        => type == typeof(IPAddress) ? new StringIPAddressFormatter<TWriteBuffer, TReadBuffer>() : null;
}

#pragma warning disable MsgPack104 // The address text is this formatter's own wire form.
public sealed partial class StringIPAddressFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, IPAddress?>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, IPAddress? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        buffer.WriteString(value.ToString());
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref IPAddress? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        string? text = buffer.ReadString();
        Assert.IsNotNull(text);
        value = IPAddress.Parse(text);
    }
}
#pragma warning restore MsgPack104
