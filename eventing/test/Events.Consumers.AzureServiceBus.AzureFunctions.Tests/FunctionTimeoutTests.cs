using Microsoft.Extensions.Configuration;

using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

namespace Events.Consumers.AzureServiceBus.AzureFunctions.Tests;

public class FunctionTimeoutTests
{
    [Test]
    [Arguments(null, null, null, "00:29:30")]
    [Arguments(null, "Dynamic", null, "00:04:30")]
    [Arguments("""{ "version": "2.0" }""", null, null, "00:29:30")]
    [Arguments("""{ /* long */ "functionTimeout": "00:10:00", }""", null, null, "00:09:30")]
    [Arguments("""{ "functionTimeout": "00:10:00" }""", "Dynamic", null, "00:09:30")]
    [Arguments("""{ "functionTimeout": "00:10:00" }""", null, "00:02:00", "00:01:30")]
    [Arguments("""{ "functionTimeout": "00:00:40" }""", null, null, "00:00:20")]
    [Arguments("""{ "functionTimeout": "-1" }""", null, null, null)]
    [Arguments("""{ "functionTimeout": """, null, null, "00:29:30")]
    public async Task Should_End_Before_The_Host_Ends_The_Function(string? hostJson, string? sku, string? setting, string? expected)
    {
        var folder = Directory.CreateTempSubdirectory("launchpad-functions-");
        try
        {
            if (hostJson is { }) await File.WriteAllTextAsync(Path.Combine(folder.FullName, "host.json"), hostJson);
            var configuration = new ConfigurationBuilder()
                               .AddInMemoryCollection(new Dictionary<string, string?> { ["WEBSITE_SKU"] = sku, ["AzureFunctionsJobHost:functionTimeout"] = setting })
                               .Build();

            var duration = FunctionTimeout.MaxDuration(configuration, folder.FullName);

            await ( duration?.ToString() ).Should().BeEqualTo(expected);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
