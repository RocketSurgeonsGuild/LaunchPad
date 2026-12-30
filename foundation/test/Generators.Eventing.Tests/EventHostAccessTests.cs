using Microsoft.CodeAnalysis;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

namespace Generators.Eventing.Tests;

/// <summary>The access rules on an event host are asked where a client connects, or the host has no endpoint.</summary>
public class EventHostAccessTests() : EventHostTest()
{
    private const string Asked = "global::Rocket.Surgery.LaunchPad.Authorization.AspNetCore.EventHostAccess.RequireAccess(endpoint, typeof(global::Sample.Host.LaunchEvents))";

    [Test]
    [MatrixDataSource]
    public async Task Should_Ask_The_Rules_Beside_What_The_Host_Asks_Without_Them([Matrix("ServerSentEvents", "SignalR")] string transport)
    {
        var plain = await Written(transport, "");
        var ruled = await Written(transport, "[RequireScope(\"launches:read\")]");

        // It does nothing for a host without a rule: the running application may have one that another generator writes, which this one can't see.
        await plain.Should().Contain(Asked);
        await plain.Should().NotContain("RequiredScopes");
        await ruled.Should().Contain(Asked);
        // The default policy of the application stays asked, so what it demands of everyone holds here too.
        await ruled.Should().Contain("RequireAuthorization()");
        await ruled.Should().Contain("KeepDefaultPolicy(endpoint)");
        await ( await Written(transport, "[RequireSignedIn]", ", Policy = [\"badge\"]") ).Should().Contain("RequireAuthorization(\"badge\")").And.Contain(Asked);
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Ask_The_Rules_Another_Generator_Writes([Matrix("ServerSentEvents", "SignalR")] string transport, [Matrix("", ", AllowAnonymous = true")] string settings) =>
        await ( await Written(transport, "", settings) ).Should().Contain(Asked);

    // What the documents publish: one of these sets is enough.
    [Test]
    [Arguments("[RequireScope(\"a\", \"b\")]", "[\"a\",\"b\"]")]
    [Arguments("[RequireScope(\"a\")] [RequireAnyScope(\"b\", \"c\")]", "[\"a\",\"b\"],[\"a\",\"c\"]")]
    [Arguments("[RequireSignedIn]", "[]")]
    [Arguments("[RequirePolicy(\"badge\")]", "[]")]
    public async Task Should_Describe_The_Scopes_A_Client_Needs(string rules, string expected)
    {
        var source = string.Concat(( await Written("ServerSentEvents", rules) ).Where(c => !char.IsWhiteSpace(c)));

        var start = source.IndexOf("RequiredScopes=", StringComparison.Ordinal);
        await start.Should().BeGreaterThan(0);
        await source[start..].Replace("newstring[]", "", StringComparison.Ordinal).Replace("newstring[][]", "", StringComparison.Ordinal).Replace('{', '[').Replace('}', ']').Should().Contain(expected);
    }

    // The documents list no scheme the endpoint doesn't take.
    [Test]
    public async Task Should_Describe_The_Schemes_The_Endpoint_Takes()
    {
        await ( await Written("ServerSentEvents", "[RequireSignedIn]", ", AuthenticationSchemes = [\"Badge\"]") ).Should().Contain("AuthenticationSchemes = new string[]");
        await ( await Written("ServerSentEvents", "", ", AuthenticationSchemes = [\"Badge\"]") ).Should().NotContain("AuthenticationSchemes = new string[]");
    }

    // Turning the error off (LPAD6010) opens nothing: there is no endpoint to map.
    [Test]
    [Arguments("ServerSentEvents")]
    [Arguments("SignalR")]
    public async Task Should_Write_No_Endpoint_Where_Nothing_Would_Ask_The_Rules(string transport)
    {
        var source = await Written(transport, "[RequireSignedIn]", isGuarded: false);

        await source.Should().Contain("AddLaunchEvents(");
        await source.Should().NotContain("MapLaunchEvents");
        await source.Should().NotContain("EventHostAccess");
    }

    // Another generator may still write a rule, which this one doesn't see: then the endpoint isn't mapped when the application runs.
    [Test]
    [MatrixDataSource]
    public async Task Should_Not_Map_A_Rule_It_Does_Not_See_Where_Nothing_Would_Ask_It([Matrix("ServerSentEvents", "SignalR")] string transport, [Matrix("", ", AllowAnonymous = true")] string settings)
    {
        const string Unasked = "if (Attribute.IsDefined(typeof(global::Sample.Host.LaunchEvents)";

        await ( await Written(transport, "", settings, isGuarded: false) ).Should().Contain(Unasked);
        await ( await Written(transport, "", settings) ).Should().NotContain(Unasked);
    }

    [Test]
    [Arguments("ServerSentEvents")]
    [Arguments("SignalR")]
    public async Task Should_Not_Open_A_Host_With_A_Rule_That_Allows_Anonymous_Clients(string transport)
    {
        var result = await Generate(transport, "[RequireScope(\"launches:read\")]", ", AllowAnonymous = true");

        await Reported(result).Should().BeEquivalentTo(["LPAD4010"]);
        await Source(result, transport).Should().NotContain("AllowAnonymous()");
        await Source(result, transport).Should().Contain(Asked);
    }

    // It is a statement about a request, which nothing would read here.
    [Test]
    [Arguments("ServerSentEvents", "[AllowAnonymousRequest]")]
    [Arguments("SignalR", "[AllowAnonymousRequest]")]
    [Arguments("ServerSentEvents", "[AllowAnonymousRequest, RequireSignedIn]")]
    public async Task Should_Write_Nothing_For_A_Host_That_Says_Its_Request_Is_Open(string transport, string rules)
    {
        var result = await Generate(transport, rules);

        await Reported(result).Distinct().Should().BeEquivalentTo(["LPAD4011"]);
        await result.FinalCompilation.SyntaxTrees.Any(tree => tree.FilePath.Contains("LaunchEvents.", StringComparison.Ordinal) && tree.FilePath.EndsWith(".g.cs", StringComparison.Ordinal)).Should().BeFalse();
    }

    // A broker decides who may read from it.
    [Test]
    public async Task Should_Report_A_Rule_On_A_Host_Without_An_Endpoint() =>
        await Reported(await Generate("AzureServiceBus", "[RequireScope(\"launches:read\")]")).Distinct().Should().Contain("LPAD4011");

    private async Task<string> Written(string transport, string rules, string settings = "", bool isGuarded = true)
    {
        var result = await Generate(transport, rules, settings, isGuarded);
        await Reported(result).Should().BeEmpty();
        return Source(result, transport);
    }

    private static string Source(GeneratorTestResults result, string transport) =>
        result.FinalCompilation.SyntaxTrees.Single(tree => tree.FilePath.Contains($"LaunchEvents.{transport}.", StringComparison.Ordinal)).ToString();

    private static IEnumerable<string> Reported(GeneratorTestResults result) =>
        result.Results.Values.SelectMany(r => r.Diagnostics).Concat(result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics)).Select(d => d.Id).Where(id => id.StartsWith("LPAD4", StringComparison.Ordinal));

    private async Task<GeneratorTestResults> Generate(string transport, string rules, string settings = "", bool isGuarded = true) =>
        await ( await EventServer() )
             .AddReferences(typeof(RequireScopeAttribute).Assembly)
             .AddReferences(isGuarded ? [typeof(EventHostAccess).Assembly] : [])
             .AddSources(
                  Usings + $$"""
                      using Rocket.Surgery.LaunchPad.Authorization;
                      namespace Sample.Host
                      {
                          {{rules}} [EventHost(EventTransport.{{transport}}{{settings}})] [Sends<RocketLaunched>] public static partial class LaunchEvents;
                      }
                      """
              )
             .Build()
             .GenerateAsync(TestContext.CancellationToken);
}
