using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using GameshowPro.Common.MessagePack;
using GameshowPro.Common.Model;
using GameshowPro.Common.Test;
using MessagePack;

// Round-trips Common's MessagePack types through GspMessagePack.AotOptions in a Native AOT executable, and compares the bytes with
// the golden values that the MessagePack 3 build of Common wrote (the same values as the unit tests). Exits 1 on any difference.

MessagePackSerializerOptions options = GspMessagePack.AotOptions;
int failures = 0;
DateTimeOffset at = new(2026, 12, 17, 10, 30, 0, TimeSpan.Zero);

Check("IPAddress v4", IPAddress.Parse("192.168.1.20"), MessagePackGoldenHex.IPAddress_V4);
Check("IPAddress v6", IPAddress.Parse("2001:db8::5"), MessagePackGoldenHex.IPAddress_V6);
Check<IPAddress?>("IPAddress null", null, "C0");
Check("IPEndPoint v4", new IPEndPoint(IPAddress.Parse("10.0.0.1"), 5000), MessagePackGoldenHex.IPEndPoint_V4);
Check("IPEndPoint v6", new IPEndPoint(IPAddress.Parse("2001:db8::5"), 65535), MessagePackGoldenHex.IPEndPoint_V6_HighPort);
Check<JsonNode?>("JsonNode", JsonNode.Parse("""{"a":1,"b":[true,null],"c":"x"}"""), MessagePackGoldenHex.JsonNode_Object, Json);
Check("JsonObject", (JsonObject)JsonNode.Parse("""{"a":1,"b":[true,null]}""")!, MessagePackGoldenHex.JsonObject, Json);
Check("JsonArray", (JsonArray)JsonNode.Parse("""[1,"two",{"three":3}]""")!, MessagePackGoldenHex.JsonArray, Json);
using (JsonDocument document = JsonDocument.Parse("""{"kind":"doc","n":7}"""))
{
    Check("JsonDocument", document, MessagePackGoldenHex.JsonDocument, static d => d?.RootElement.GetRawText() ?? "null");
}
using (JsonDocument document = JsonDocument.Parse("""[1,2,{"x":null}]"""))
{
    Check<JsonElement?>("JsonElement", document.RootElement.Clone(), MessagePackGoldenHex.JsonElement, static e => e?.GetRawText() ?? "null");
}
Check("AssemblyName", new AssemblyName("Sample.Assembly, Version=1.2.3.4, Culture=neutral, PublicKeyToken=null"), MessagePackGoldenHex.AssemblyName, static a => a?.FullName ?? "null");
CheckException();
Check("ClockStep", new ClockStep(at, TimeSpan.FromSeconds(-2)), MessagePackGoldenHex.ClockStep);
Check("ClockStatus full", new ClockStatus("boot:abc", "ntp:time.example.com", ClockQuality.Ntp, TimeSpan.FromMilliseconds(3), new ClockStep(at, TimeSpan.FromSeconds(-2)), at.AddMinutes(5), "synced"), MessagePackGoldenHex.ClockStatus_Full);
Check("ClockStatus minimal", new ClockStatus("boot:abc", "system:x", ClockQuality.System, null), MessagePackGoldenHex.ClockStatus_Minimal);
Check("ClockStatus small", new ClockStatus("m", "a", ClockQuality.PtpHardware, TimeSpan.FromTicks(5), new ClockStep(DateTimeOffset.MinValue.AddTicks(1), TimeSpan.FromTicks(-1)), null, ""), MessagePackGoldenHex.ClockStatus_SmallValues);
Check("ServiceState", new ServiceState("svc-key", "Service name", RemoteServiceStates.Warning, "1 warning", null,
    new ObservableDictionary<string, ServiceState>
    {
        ["gpi"] = new ServiceState("gpi", "GPI card", RemoteServiceStates.Connected, "OK", 1.0),
        ["audio"] = new ServiceState("audio", null, RemoteServiceStates.Disconnected, null, 0.25, null),
    }), MessagePackGoldenHex.ServiceState_Tree, ServiceStateText);
Check<ServiceState?>("ServiceState null", null, "90", ServiceStateText);
Check("EdgeReport", new EdgeReport(1, 5, 3, TimeSpan.FromMilliseconds(250), true, false, TimeSpan.FromSeconds(2)), MessagePackGoldenHex.EdgeReport_Full);
Check("EdgeReport nulls", new EdgeReport(2, 300, null, null, false, true, null), MessagePackGoldenHex.EdgeReport_Nulls);
Check("LockoutReport", new LockoutReport(1, 7, TimeSpan.FromMilliseconds(30), true), MessagePackGoldenHex.LockoutReport);
Check("LockoutReport large", new LockoutReport(70000, -1, TimeSpan.FromDays(400), false), MessagePackGoldenHex.LockoutReport_LargeValues);
Check("TriggerDefinition", new TriggerDefinition(3, true), MessagePackGoldenHex.TriggerDefinition);
Check("TriggerRandomRequest", new TriggerRandomRequest([new TriggerDefinition(1, false), new TriggerDefinition(200, true)], TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2.5)), MessagePackGoldenHex.TriggerRandomRequest,
    static r => r is null ? "null" : $"[{string.Join(", ", r.Inputs)}] {r.MinimumTime} {r.MaximumTime}");
Check("TriggerRandomResponse", new TriggerRandomResponse(), "90");
Check("Nullable helpers", new NullableSequence(42, null, -70000, TimeSpan.FromSeconds(12), null, 0.5, true, "alpha", null, IPAddress.Parse("192.168.1.42"), null, new TriggerDefinition(4, false)), MessagePackGoldenHex.NullableHelpers);

Console.WriteLine(failures == 0 ? "All MessagePack golden checks passed under Native AOT." : $"{failures} MessagePack golden check(s) failed.");
return failures == 0 ? 0 : 1;

void Check<T>(string name, T value, string hex, Func<T?, string>? show = null)
{
    show ??= static v => v?.ToString() ?? "null";
    try
    {
        string written = Convert.ToHexString(MessagePackSerializer.Serialize(value, options));
        T? back = MessagePackSerializer.Deserialize<T>(Convert.FromHexString(hex), options);
        string again = Convert.ToHexString(MessagePackSerializer.Serialize(back, options));
        bool ok = written == hex && again == hex && show(value) == show(back);
        Report(ok, name, ok ? null : $"expected {hex}\n        written  {written}\n        again    {again}\n        value    {show(value)}\n        read     {show(back)}");
    }
    catch (Exception ex)
    {
        Report(false, name, $"{ex.GetType().Name}: {ex.Message}");
    }
}

void CheckException()
{
    const string Name = "Exception";
    try
    {
        string written = Convert.ToHexString(MessagePackSerializer.Serialize<Exception?>(new InvalidOperationException("outer", new ArgumentException("inner")), options));
        Exception? back = MessagePackSerializer.Deserialize<Exception?>(Convert.FromHexString(MessagePackGoldenHex.Exception_WithInner), options);
        bool ok = written == MessagePackGoldenHex.Exception_WithInner
            && back is ExceptionFormatter.FormattedException { ClassName: "System.InvalidOperationException", Message: "outer" }
            && back.InnerException is ExceptionFormatter.FormattedException { ClassName: "System.ArgumentException", Message: "inner", InnerException: null };
        Report(ok, Name, ok ? null : $"written {written}, read {back}");
    }
    catch (Exception ex)
    {
        Report(false, Name, $"{ex.GetType().Name}: {ex.Message}");
    }
}

void Report(bool ok, string name, string? detail)
{
    if (!ok)
    {
        failures++;
    }
    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}{(detail is null ? "" : $"\n        {detail}")}");
}

static string Json<T>(T? node) where T : JsonNode => node?.ToJsonString() ?? "null";

static string ServiceStateText(ServiceState? state) => state is null
    ? "null"
    : $"{state.Key}|{state.Name}|{state.AggregateState}|{state.Detail}|{state.Progress}[{string.Join(", ", state.Children.Values.Select(ServiceStateText))}]";
