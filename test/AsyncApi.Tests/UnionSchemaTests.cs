using System.Text.Json;
using System.Text.Json.Nodes;

using AsyncApi.Tests.Contracts;

using Bielu.AspNetCore.AsyncApi.Services;

using Corvus.Text.Json.Validator;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Weather = AsyncApi.Tests.Contracts.Weather;

namespace AsyncApi.Tests;

/// <summary>
///     A document names the unions of its events and their cases after their types, so whoever reads it has no name to invent. The document of
///     <see cref="UnionEvents" /> has them in every place, which its snapshot shows.
/// </summary>
public class UnionSchemaTests
{
    [Test]
    public async Task Should_Refer_To_Every_Schema_It_Has_And_Have_Every_Schema_It_Refers_To()
    {
        await using var app = await Application.Start();
        var document = await app.Read("internal-v4");

        var reached = new HashSet<string>();
        var next = new Queue<JsonNode?>([document["channels"]]);
        while (next.TryDequeue(out var node))
        {
            foreach (var reference in References(node).Where(reached.Add)) next.Enqueue(document["components"]!["schemas"]![reference]!);
        }

        await reached.Should().BeEquivalentTo(document["components"]!["schemas"]!.AsObject().Select(static z => z.Key));
    }

    // Their names start with a capital there, and a union with a case without members has no cases at all.
    [Test]
    [Arguments("MissionOutcome", "Landed,Lost")]
    [Arguments("RocketPart", "RocketStage,Payload")]
    public async Task Should_Name_The_Cases_As_The_OpenApi_Document_Does(string union, string cases)
    {
        await using var app = await Application.Start(map: static app =>
            {
                Application.MapHosts(app);
                app.MapGet("/outcome", static () => Results.NoContent()).Produces<MissionOutcome>();
                app.MapGet("/part", static () => Results.NoContent()).Produces<RocketPart>();
            }
        );

        var operations = Cases(JsonNode.Parse(await app.Document("v1", "openapi"))!, union);
        var events = Cases(await app.Read("internal-v4"), Key(union));

        await string.Join(",", operations).Should().BeEqualTo(cases);
        await events.Should().BeEquivalentTo(operations.Select(Key));

        static string Key(string name) => char.ToLowerInvariant(name[0]) + name[1..];

        static string[] Cases(JsonNode document, string name) =>
            [.. document["components"]!["schemas"]![name]!["anyOf"]!.AsArray().Select(static z => z!["$ref"]!.GetValue<string>().Split('/')[^1])];
    }

    // An application's own names needn't tell two types of one name apart.
    [Test]
    public async Task Should_Not_Mix_Up_Two_Cases_The_Application_Gives_One_Name()
    {
        await using var app = await Application.Start(static builder => builder.Services.Configure<AsyncApiOptions>(
                                                          "internal-v4",
                                                          static options => options.CreateSchemaReferenceId = static type => AsyncApiOptions.CreateDefaultSchemaReferenceId(type)
                                                      )
        );

        var schemas = ( await app.Read("internal-v4") )["components"]!["schemas"]!;

        await schemas["missionOutcome"]!["anyOf"]![0]!["$ref"]!.GetValue<string>().Should().NotBeEqualTo(schemas["weatherOutcome"]!["anyOf"]![0]!["$ref"]!.GetValue<string>());
    }

    // The names change the document and not the events: what is sent is what the schema says.
    [Test]
    public async Task Should_Describe_The_Json_Of_The_Events()
    {
        await using var app = await Application.Start();
        var document = await app.Read("internal-v4");
        var json = app.Services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

        MissionOutcome landed = new Landed("LZ-1");
        MissionOutcome lost = new Lost("T+90", 1200);
        Weather.WeatherOutcome storm = new Weather.Lost("Ida");
        RocketPart payload = new Payload(12.5);
        RocketPart stage = new RocketStage("second", [payload], payload, null);
        CountdownState done = new CountdownState.Done();
        CountdownState over = landed;
        var history = new Dictionary<string, MissionOutcome> { ["39A"] = lost };

        await Matches("launchReviewed", new LaunchReviewed(landed, null, [landed, lost], history, storm, LaunchWindow.Backup)).Should().BeTrue();
        await Matches("launchReviewed", new LaunchReviewed(landed, lost, [], history, storm, 3)).Should().BeTrue();
        await Matches("rocketPart", (RocketPart)new RocketStage("first", [stage, payload], stage, new("zero", [], payload, null))).Should().BeTrue();
        await Matches("countdownState", done).Should().BeTrue();
        await Matches("countdownState", over).Should().BeTrue();
        await Matches("convoyLeft", new ConvoyLeft(new(new Crate([new(new Tank(5))])))).Should().BeTrue();
        await Matches("weatherOutcome", storm).Should().BeTrue();
        // The same case of another union.
        await Matches("weatherOutcome", lost).Should().BeFalse();
        await JsonSerializer.Serialize(lost, json.GetTypeInfo<MissionOutcome>()).Should().BeEqualTo("""{"lastContact":"T+90","altitude":1200}""");

        bool Matches<T>(string name, T value)
        {
            var schema = new JsonObject
            {
                ["$schema"] = "http://json-schema.org/draft-07/schema#",
                ["allOf"] = new JsonArray(new JsonObject { ["$ref"] = $"#/components/schemas/{name}" }),
                ["components"] = document["components"]!.DeepClone(),
            };
            return JsonSchema.FromText(schema.ToJsonString(), $"https://example.com/{name}.json").Validate(JsonSerializer.Serialize(value, json.GetTypeInfo<T>()));
        }
    }

    private static IEnumerable<string> References(JsonNode? node) =>
        node switch
        {
            JsonObject value => value.SelectMany(
                static z => z is { Key: "$ref", Value: JsonValue text } && text.GetValue<string>().StartsWith("#/components/schemas/", StringComparison.Ordinal)
                    ? [text.GetValue<string>().Split('/')[^1]]
                    : References(z.Value)
            ),
            JsonArray items => items.SelectMany(References),
            _ => [],
        };
}
