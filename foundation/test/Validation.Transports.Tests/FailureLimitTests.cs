using System.Text;
using System.Text.Json.Nodes;

using Grpc.Core;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Validation;

using static Validation.Transports.Tests.Clients;

namespace Validation.Transports.Tests;

/// <summary>What a client reads where there is more wrong with its request than an answer may say, over every transport.</summary>
public class FailureLimitTests
{
    private const string More = "There are more failures than are listed here";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    private static readonly string[] Hosts = ["minimal", "controller", "code", "proto", "graphql"];
    private static readonly string[] Names = ["load", "track", "drop"];

    public static IEnumerable<(string Host, string Operation)> Operations() =>
        from host in Hosts
        from operation in Names
        where (host, operation) is not ("graphql", "track")
        select (host, operation);

    // The name breaks two rules.
    [Test]
    [MethodDataSource(nameof(Operations))]
    public async Task Should_List_As_Many_Failures_As_There_May_Be_And_Say_That_There_Are_More(string host, string operation)
    {
        await using var app = await InvalidRequestTests.Start(static services => services.Configure<ValidationLimits>(static limits => limits.MaxFailures = 1));

        await ( await Codes(app, host, operation, "x") ).Should().BeEquivalentTo(["Name:MinLength", ":MoreFailures"], CollectionOrdering.Matching);
    }

    [Test]
    [MethodDataSource(nameof(Operations))]
    public async Task Should_Report_A_Pattern_That_Takes_Too_Long_As_A_Failure_Of_Its_Rule(string host, string operation)
    {
        await using var app = await InvalidRequestTests.Start(static services => services.Configure<ValidationLimits>(static limits => limits.MaxPatternTime = TimeSpan.FromMilliseconds(100)));

        await ( await Codes(app, host, operation, "F" + new string('a', 60) + "!") ).Should().BeEquivalentTo(["Name:Matches"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("code", "load")]
    [Arguments("code", "track")]
    [Arguments("proto", "load")]
    [Arguments("proto", "drop")]
    public async Task Should_Keep_The_Trailers_And_The_Detail_Of_Grpc_Within_Their_Size(string service, string operation)
    {
        await using var app = await InvalidRequestTests.Start(
            static services => services.Configure<ValidationLimits>(
                static limits =>
                {
                    limits.MaxFailuresSize = 256;
                    limits.MaxDetailSize = 256;
                }
            )
        );

        var exception = await Rejected(app, service, operation, "x");

        // Neither failure fits beside the entry that says that there are more.
        await Convert.ToBase64String(exception.Trailers.GetValueBytes("validation-failures-bin")!).Length.Should().BeLessThanOrEqualTo(256);
        await JsonNode.Parse(Failures(exception)!)!.AsArray().Select(static z => z!["code"]!.GetValue<string>()).Should().BeEquivalentTo(["MoreFailures"], CollectionOrdering.Matching);
        await exception.Status.Detail.Should().BeEqualTo("One or more validation errors occurred.\nName: Name must be at least 3 characters long\nName: Name is not in the expected format");
        await exception.Trailers.GetValue("case").Should().BeEqualTo("UnprocessableEntity");
    }

    [Test]
    [Arguments("minimal")]
    [Arguments("controller")]
    [Arguments("code")]
    [Arguments("proto")]
    public async Task Should_Keep_The_Notices_Within_Their_Size_And_Say_That_They_Were_Cut(string host)
    {
        await using var app = await InvalidRequestTests.Start(
            static services => services
                              .AddSingleton<IValidationMessageProvider, LongMessages>()
                              .Configure<ValidationLimits>(static limits => limits.MaxNoticesSize = 256)
        );

        string notices;
        if (host is "code" or "proto")
        {
            var bytes = ( await Call(app, host, "load", "Falcon", crew: 9) ).Trailers.GetValueBytes("validation-notices-bin")!;
            await Convert.ToBase64String(bytes).Length.Should().BeLessThanOrEqualTo(256);
            notices = Encoding.UTF8.GetString(bytes);
        }
        else
        {
            using var response = await app.GetTestClient().PostAsJsonAsync(new Uri($"api/{host}-cargo/load", UriKind.Relative), new { name = "Falcon", crew = 9 }, Cancellation);
            notices = response.Headers.GetValues("Validation-Notices").Single();
            await notices.Length.Should().BeLessThanOrEqualTo(256);
        }

        await JsonNode.Parse(notices)!.AsArray().Select(static z => z!["code"]!.GetValue<string>()).Should().BeEquivalentTo(["MoreFailures"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("code")]
    [Arguments("proto")]
    public async Task Should_Cut_The_Detail_Of_Grpc_And_Say_So(string service)
    {
        await using var app = await InvalidRequestTests.Start(
            static services => services
                              .AddSingleton<IValidationMessageProvider, LongMessages>()
                              .Configure<ValidationLimits>(static limits => limits.MaxDetailSize = 256)
        );

        var exception = await Rejected(app, service, "load", "x");

        await exception.Status.Detail.Should().BeEqualTo("One or more validation errors occurred.\n" + More);
    }

    // The fields of an operation share the time: the second name is fine, and nobody can look at it any more.
    [Test]
    public async Task Should_Limit_The_Time_Of_All_The_Fields_Of_A_GraphQL_Operation_Together()
    {
        await using var app = await InvalidRequestTests.Start(static services => services.Configure<ValidationLimits>(static limits => limits.MaxPatternTime = TimeSpan.FromMilliseconds(100)));

        var answer = await Query(
            app,
            $$"""first: loadCargo(request: { name: "F{{new string('a', 60)}}!", crew: 1 }) { name } second: loadCargo(request: { name: "Falcon", crew: 1 }) { name }"""
        );

        await answer["errors"]!
             .AsArray()
             .Select(static z => z!["path"]![0]!.GetValue<string>() + ":" + ByPath(z["extensions"]!["errors"]!).Single())
             .Should()
             .BeEquivalentTo(["first:Name:Matches", "second:Name:Matches"], CollectionOrdering.Any);
    }

    private static async Task<string[]> Codes(WebApplication app, string host, string operation, string name)
    {
        switch (host)
        {
            case "graphql":
                var answer = await Query(app, $$"""{{operation}}Cargo(request: { name: "{{name}}", crew: 1 }) {{( operation == "load" ? "{ name }" : "" )}}""");
                return ByPath(answer["errors"]!.AsArray().Single()!["extensions"]!["errors"]!);

            case "code" or "proto":
                var exception = await Rejected(app, host, operation, name);
                await exception.StatusCode.Should().BeEqualTo(StatusCode.InvalidArgument);
                await exception.Status.Detail.EndsWith("\n" + More, StringComparison.Ordinal).Should().BeEqualTo(name == "x");
                return [.. JsonNode.Parse(Failures(exception)!)!.AsArray().Select(static z => z!["path"]!.GetValue<string>() + ":" + z["code"]!.GetValue<string>())];

            default:
                using (var response = await app.GetTestClient().PostAsJsonAsync(new Uri($"api/{host}-cargo/{operation}", UriKind.Relative), new { name, crew = 1 }, Cancellation))
                {
                    await ( (int)response.StatusCode ).Should().BeEqualTo(422);
                    return ByPath(( await response.Content.ReadFromJsonAsync<JsonObject>(Cancellation) )!["errors"]!);
                }
        }
    }

    private static string[] ByPath(JsonNode errors) =>
        [.. errors.AsObject().SelectMany(static member => member.Value!.AsArray().Select(error => member.Key + ":" + error!["code"]!.GetValue<string>()))];

    private sealed class LongMessages : IValidationMessageProvider
    {
        public string? GetTemplate(string code, string defaultTemplate) => code == ValidationLimits.MoreFailures ? null : new('x', 300);
    }
}
