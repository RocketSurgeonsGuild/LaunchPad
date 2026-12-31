using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Hosting.Generated;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Hosting.Joints.Tests;

/// <summary>
///     The joint that has Serilog log JSON as the structure it holds.
/// </summary>
public class SystemTextJsonJointTests
{
    [Test]
    [Arguments("""{ "name": "Falcon", "engines": [9, 1] }""", """{ name: "Falcon", engines: [9, 1] }""")]
    [Arguments("[true, false, null, 1.5]", "[True, False, null, 1.5]")]
    // More than a decimal can hold.
    [Arguments("1e400", "\"1e400\"")]
    // A structure can't have a property without a name. The last of two properties with one name counts, as it does in JSON.
    [Arguments("""{ "": 1, "a": 2, "a": 3 }""", """[("": 1), ("a": 3)]""")]
    public async Task Should_Log_The_Structure_Json_Holds(string json, string logged)
    {
        using var document = JsonDocument.Parse(json);

        await ( await Log(document) ).Should().BeEqualTo(logged);
        await ( await Log(document.RootElement) ).Should().BeEqualTo(logged);
    }

    [Test]
    public async Task Should_Log_An_Element_Without_A_Value_As_Null() => await ( await Log(default(JsonElement)) ).Should().BeEqualTo("null");

    [Test]
    public async Task Should_Leave_Other_Values_To_Serilog() => await ( await Log(new { Name = "Falcon" }) ).Should().BeEqualTo("""{ Name: "Falcon" }""");

    private static async Task<string> Log(object value)
    {
        var sink = new LastEvent();
        var configuration = new LoggerConfiguration().WriteTo.Sink(sink);
        new LaunchPadSerilogSystemTextJsonJoint().Register(await JointContext.Create(), new ServiceCollection(), configuration);
        await using var logger = configuration.CreateLogger();

        logger.Information("{@Value}", value);

        return sink.Event!.Properties["Value"].ToString();
    }

    private sealed class LastEvent : ILogEventSink
    {
        public LogEvent? Event { get; private set; }
        public void Emit(LogEvent logEvent) => Event = logEvent;
    }
}
