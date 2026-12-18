namespace GameshowPro.Common.Test;

/// <summary>
/// The wire contract of every Common formatter and MessagePack model, pinned as bytes.
/// </summary>
/// <remarks>
/// The bytes are in <see cref="MessagePackGoldenHex"/>, captured from the MessagePack 3 build of Common (1.8). Processes built on
/// MessagePack 3 and on MessagePack 4 exchange these payloads, so a later build must write exactly these bytes and read them back,
/// through both the JIT and the Native AOT options. Do not change a constant to make a test pass: a difference is a wire break.
/// </remarks>
#if WPF
// The Windows configurations target a Windows-only TFM, so every test class is platform-specific (MSTEST0084).
[OSCondition(OperatingSystems.Windows)]
#endif
[TestClass]
public class TestMessagePackGolden
{
    private const string Nil = "C0";

    // ---------------------------------------------------------------- BCL formatters

    [TestMethod]
    public void IPAddress_V4() => AssertWire(IPAddress.Parse("192.168.1.20"), MessagePackGoldenHex.IPAddress_V4);

    [TestMethod]
    public void IPAddress_V6() => AssertWire(IPAddress.Parse("2001:db8::5"), MessagePackGoldenHex.IPAddress_V6);

    [TestMethod]
    public void IPAddress_Null() => AssertWire<IPAddress?>(null, Nil);

    [TestMethod]
    public void IPEndPoint_V4() => AssertWire(new IPEndPoint(IPAddress.Parse("10.0.0.1"), 5000), MessagePackGoldenHex.IPEndPoint_V4);

    [TestMethod]
    public void IPEndPoint_V6_HighPort() => AssertWire(new IPEndPoint(IPAddress.Parse("2001:db8::5"), 65535), MessagePackGoldenHex.IPEndPoint_V6_HighPort);

    [TestMethod]
    public void IPEndPoint_Null() => AssertWire<IPEndPoint?>(null, Nil);

    [TestMethod]
    public void JsonNode_Object() => AssertWire<JsonNode?>(JsonNode.Parse("""{"a":1,"b":[true,null],"c":"x"}"""), MessagePackGoldenHex.JsonNode_Object, JsonText);

    [TestMethod]
    public void JsonObject_Wire() => AssertWire((JsonObject)JsonNode.Parse("""{"a":1,"b":[true,null]}""")!, MessagePackGoldenHex.JsonObject, JsonText);

    [TestMethod]
    public void JsonArray_Wire() => AssertWire((JsonArray)JsonNode.Parse("""[1,"two",{"three":3}]""")!, MessagePackGoldenHex.JsonArray, JsonText);

    [TestMethod]
    public void JsonNode_Null() => AssertWire<JsonNode?>(null, Nil);

    [TestMethod]
    public void JsonDocument_Wire()
    {
        using JsonDocument document = JsonDocument.Parse("""{"kind":"doc","n":7}""");
        AssertWire(document, MessagePackGoldenHex.JsonDocument, static d => d is null ? "null" : d.RootElement.GetRawText());
    }

    [TestMethod]
    public void JsonElement_Wire()
    {
        using JsonDocument document = JsonDocument.Parse("""[1,2,{"x":null}]""");
        AssertWire<JsonElement?>(document.RootElement.Clone(), MessagePackGoldenHex.JsonElement, static e => e?.GetRawText() ?? "null");
    }

    [TestMethod]
    public void JsonElement_Null() => AssertWire<JsonElement?>(null, Nil, static e => e?.GetRawText() ?? "null");

    [TestMethod]
    public void AssemblyName_Wire() => AssertWire(
        new AssemblyName("Sample.Assembly, Version=1.2.3.4, Culture=neutral, PublicKeyToken=null"),
        MessagePackGoldenHex.AssemblyName,
        static a => a?.FullName ?? "null");

    [TestMethod]
    public void Exception_WithInner()
    {
        // The formatter writes the runtime type name, so a deserialized exception (a FormattedException) does not write the
        // same bytes again. Check what is written, and what is read back.
        const string Hex = MessagePackGoldenHex.Exception_WithInner;
        Exception value = new InvalidOperationException("outer", new ArgumentException("inner"));
        foreach (MessagePackSerializerOptions options in AllOptions)
        {
            Assert.AreEqual(Hex, Convert.ToHexString(Serialize<Exception?>(value, options)));
            Exception? back = Deserialize<Exception?>(Convert.FromHexString(Hex), options);
            Assert.IsNotNull(back);
            Assert.AreEqual("outer", back.Message);
            Assert.AreEqual("System.InvalidOperationException", ((ExceptionFormatter.FormattedException)back).ClassName);
            Assert.IsNotNull(back.InnerException);
            Assert.AreEqual("inner", back.InnerException.Message);
            Assert.AreEqual("System.ArgumentException", ((ExceptionFormatter.FormattedException)back.InnerException).ClassName);
            Assert.IsNull(back.InnerException.InnerException);
        }
    }

    [TestMethod]
    public void Exception_Null() => AssertWire<Exception?>(null, Nil, static e => e?.Message ?? "null");

    // ---------------------------------------------------------------- Clocks

    private static readonly DateTimeOffset s_at = new(2026, 12, 17, 10, 30, 0, TimeSpan.Zero);

    [TestMethod]
    public void ClockStep_Wire() => AssertWire(new ClockStep(s_at, TimeSpan.FromSeconds(-2)), MessagePackGoldenHex.ClockStep);

    [TestMethod]
    public void ClockStatus_Full() => AssertWire(
        new ClockStatus("boot:abc", "ntp:time.example.com", ClockQuality.Ntp, TimeSpan.FromMilliseconds(3), new ClockStep(s_at, TimeSpan.FromSeconds(-2)), s_at.AddMinutes(5), "synced"),
        MessagePackGoldenHex.ClockStatus_Full);

    [TestMethod]
    public void ClockStatus_Minimal() => AssertWire(new ClockStatus("boot:abc", "system:x", ClockQuality.System, null), MessagePackGoldenHex.ClockStatus_Minimal);

    [TestMethod]
    public void ClockStatus_SmallValues() => AssertWire(
        new ClockStatus("m", "a", ClockQuality.PtpHardware, TimeSpan.FromTicks(5), new ClockStep(DateTimeOffset.MinValue.AddTicks(1), TimeSpan.FromTicks(-1)), null, ""),
        MessagePackGoldenHex.ClockStatus_SmallValues);

    [TestMethod]
    public void ClockStatus_Null() => AssertWire<ClockStatus?>(null, Nil);

    // ---------------------------------------------------------------- Models

    [TestMethod]
    public void ServiceState_Tree()
    {
        ServiceState value = new("svc-key", "Service name", RemoteServiceStates.Warning, "1 warning", null,
            new ObservableDictionary<string, ServiceState>
            {
                ["gpi"] = new ServiceState("gpi", "GPI card", RemoteServiceStates.Connected, "OK", 1.0),
                ["audio"] = new ServiceState("audio", null, RemoteServiceStates.Disconnected, null, 0.25, null),
            });
        AssertWire(value, MessagePackGoldenHex.ServiceState_Tree, ServiceStateText);
    }

    [TestMethod]
    public void ServiceState_Null() => AssertWire<ServiceState?>(null, "90", ServiceStateText);

    [TestMethod]
    public void EdgeReport_Full() => AssertWire(new EdgeReport(1, 5, 3, TimeSpan.FromMilliseconds(250), true, false, TimeSpan.FromSeconds(2)), MessagePackGoldenHex.EdgeReport_Full);

    [TestMethod]
    public void EdgeReport_Nulls() => AssertWire(new EdgeReport(2, 300, null, null, false, true, null), MessagePackGoldenHex.EdgeReport_Nulls);

    [TestMethod]
    public void LockoutReport_Wire() => AssertWire(new LockoutReport(1, 7, TimeSpan.FromMilliseconds(30), true), MessagePackGoldenHex.LockoutReport);

    [TestMethod]
    public void LockoutReport_LargeValues() => AssertWire(new LockoutReport(70000, -1, TimeSpan.FromDays(400), false), MessagePackGoldenHex.LockoutReport_LargeValues);

    [TestMethod]
    public void TriggerDefinition_Wire() => AssertWire(new TriggerDefinition(3, true), MessagePackGoldenHex.TriggerDefinition);

    [TestMethod]
    public void TriggerRandomRequest_Wire() => AssertWire(
        new TriggerRandomRequest([new TriggerDefinition(1, false), new TriggerDefinition(200, true)], TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2.5)),
        MessagePackGoldenHex.TriggerRandomRequest,
        static r => r is null ? "null" : $"[{string.Join(", ", r.Inputs)}] {r.MinimumTime} {r.MaximumTime}");

    [TestMethod]
    public void TriggerRandomResponse_Wire() => AssertWire(new TriggerRandomResponse(), "90");

    // ---------------------------------------------------------------- Nullable helpers

    [TestMethod]
    public void NullableHelpers() => AssertWire(
        new NullableSequence(42, null, -70000, TimeSpan.FromSeconds(12), null, 0.5, true, "alpha", null, IPAddress.Parse("192.168.1.42"), null, new TriggerDefinition(4, false)),
        MessagePackGoldenHex.NullableHelpers);

    // ---------------------------------------------------------------- Typeless

    [TestMethod]
    public void Typeless_ObjectSlot()
    {
        // Written by MessagePack 3 as the TriggerGate service configured its hub: the application's resolvers, then
        // TypelessObjectResolver. Only the object slot carries a type name; DateTime keeps the timestamp form.
        const string Hex = MessagePackGoldenHex.Typeless_ObjectSlot;
        GoldenEnvelope value = new() { Payload = new GoldenItem { Name = "boxed", At = new DateTime(2026, 12, 17, 10, 30, 0, DateTimeKind.Utc) }, Stamp = new DateTime(2026, 12, 17, 10, 31, 0, DateTimeKind.Utc) };
        Assert.AreEqual(Hex, Convert.ToHexString(SerializeTypeless(value)));
        GoldenEnvelope? back = DeserializeTypeless<GoldenEnvelope>(Convert.FromHexString(Hex));
        Assert.IsNotNull(back);
        Assert.AreEqual(value.Stamp, back.Stamp);
        GoldenItem item = (GoldenItem)back.Payload!;
        Assert.AreEqual("boxed", item.Name);
        Assert.AreEqual(new DateTime(2026, 12, 17, 10, 30, 0, DateTimeKind.Utc), item.At);
        Assert.AreEqual(Hex, Convert.ToHexString(SerializeTypeless(back)));
    }

    [MessagePackObject]
    public class GoldenEnvelope
    {
        [Key(0)]
        public object? Payload { get; set; }

        [Key(1)]
        public DateTime Stamp { get; set; }
    }

    [MessagePackObject]
    public class GoldenItem
    {
        [Key(0)]
        public string? Name { get; set; }

        [Key(1)]
        public DateTime At { get; set; }
    }

    // ---------------------------------------------------------------- Plumbing

    private static readonly MessagePackSerializerOptions s_typelessOptions = GspMessagePack.CreateTypelessOptions([typeof(GoldenItem)]);

    /// <summary>The options every value is checked with: the JIT chain, and the Native AOT chain (which also proves that the generator prepared each type).</summary>
    private static IEnumerable<MessagePackSerializerOptions> AllOptions => [GspMessagePack.Options, GspMessagePack.AotOptions];

    private static byte[] Serialize<T>(T value, MessagePackSerializerOptions options) => MessagePackSerializer.Serialize(value, options);

    private static T? Deserialize<T>(byte[] bytes, MessagePackSerializerOptions options) => MessagePackSerializer.Deserialize<T>(bytes, options);

    private static byte[] Serialize<T>(T value) => Serialize(value, GspMessagePack.Options);

    private static T? Deserialize<T>(byte[] bytes) => Deserialize<T>(bytes, GspMessagePack.Options);

    private static byte[] SerializeTypeless<T>(T value) => MessagePackSerializer.Serialize(value, s_typelessOptions);

    private static T? DeserializeTypeless<T>(byte[] bytes) => MessagePackSerializer.Deserialize<T>(bytes, s_typelessOptions);

    // ---------------------------------------------------------------- Assertions

    /// <summary>
    /// For each of <see cref="AllOptions"/>: writes <paramref name="value"/> and compares the bytes with <paramref name="hex"/>, then
    /// reads <paramref name="hex"/>, compares the value, and writes it again.
    /// </summary>
    private static void AssertWire<T>(T value, string hex, Func<T?, string>? show = null)
    {
        show ??= static v => v?.ToString() ?? "null";
        foreach (MessagePackSerializerOptions options in AllOptions)
        {
            string chain = ReferenceEquals(options, GspMessagePack.AotOptions) ? "AOT" : "JIT";
            Assert.AreEqual(hex, Convert.ToHexString(Serialize(value, options)), $"{chain}: written bytes of {show(value)}");
            T? back = Deserialize<T>(Convert.FromHexString(hex), options);
            Assert.AreEqual(show(value), show(back), $"{chain}: value read back");
            Assert.AreEqual(hex, Convert.ToHexString(Serialize(back, options)), $"{chain}: bytes written again from the value read back");
        }
    }

    private static string JsonText<T>(T? node) where T : JsonNode => node?.ToJsonString() ?? "null";

    private static string ServiceStateText(ServiceState? state) => state is null
        ? "null"
        : $"{state.Key}|{state.Name}|{state.AggregateState}|{state.Detail}|{state.Progress}[{string.Join(", ", state.Children.Values.Select(ServiceStateText))}]";
}
