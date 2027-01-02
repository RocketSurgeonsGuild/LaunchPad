using System.Text.Json;
using System.Text.Json.Nodes;
using Bielu.AspNetCore.AsyncApi.Services;
using Corvus.Text.Json.Validator;
using Events.AsyncApi.Tests.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Weather = Events.AsyncApi.Tests.Contracts.Weather;

namespace Events.AsyncApi.Tests;

/// <summary>
///     A document names the types in its events, so whoever reads it has no name to invent. The document of <see cref="UnionEvents" /> has unions
///     and their cases in every place, and the one of <see cref="PlanEvents" /> every other kind of type, which their snapshots show.
/// </summary>
public class EventSchemaTests
{
    [Test]
    [Arguments("internal")]
    [Arguments("internal-v3")]
    [Arguments("internal-v4")]
    [Arguments("internal-v5")]
    [Arguments("private")]
    [Arguments("private-v3")]
    [Arguments("public-v2")]
    public async Task Should_Refer_To_Every_Schema_It_Has_And_Have_Every_Schema_It_Refers_To(string name)
    {
        await using var app = await Application.Start();
        var document = await app.Read(name);

        await Reached(document, document["channels"]).Should().BeEquivalentTo(document["components"]!["schemas"]!.AsObject().Select(static z => z.Key));
    }

    // An object in an event has a name wherever it is, so nobody has to make one up. Only a type with a name of its own is an object with
    // properties; a dictionary has none.
    [Test]
    [Arguments("internal")]
    [Arguments("internal-v3")]
    [Arguments("internal-v4")]
    [Arguments("internal-v5")]
    [Arguments("private")]
    [Arguments("private-v3")]
    [Arguments("public-v2")]
    public async Task Should_Have_No_Object_Without_A_Name(string name)
    {
        await using var app = await Application.Start();
        var document = await app.Read(name);

        var unnamed = document["components"]!["schemas"]!.AsObject().SelectMany(static z => Inside(z.Value)).Where(static z => z.ContainsKey("properties"));

        await unnamed.Select(static z => z.GetPath()).Should().BeEmpty();

        static IEnumerable<JsonObject> Inside(JsonNode? node) =>
            node switch
            {
                JsonObject value => value.SelectMany(static z => z.Value is JsonObject inner && z.Key != "properties" ? [inner, .. Inside(inner)] : Inside(z.Value)),
                JsonArray items => items.SelectMany(static z => z is JsonObject inner ? [inner, .. Inside(inner)] : Inside(z)),
                _ => [],
            };
    }

    // Objects, enums, domain primitives, derived types: whatever has a name there has the same one here, and nothing else has.
    [Test]
    public async Task Should_Name_The_Types_The_OpenApi_Document_Names()
    {
        await using var app = await Application.Start(map: static app =>
            {
                Application.MapHosts(app);
                app.MapGet("/plan", static () => Results.NoContent()).Produces<LaunchPlanned>();
            }
        );

        var operations = JsonNode.Parse(await app.Document("v1", "openapi"))!;
        var events = await app.Read("internal-v5");

        await Reached(events, events["channels"]).Should().BeEquivalentTo(Reached(operations, operations["paths"]).Select(Key));
    }

    // Its own JSON converter writes a domain primitive, so the serializer's metadata says nothing of it: Primitives' joint describes it as the
    // value it is written as, with its rules, or whoever reads the document could make no type of it.
    [Test]
    public async Task Should_Describe_A_Domain_Primitive_As_Its_Value()
    {
        await using var app = await Application.Start();
        var schemas = ( await app.Read("internal-v5") )["components"]!["schemas"]!;

        await schemas["padCode"]!.ToJsonString().Should().BeEqualTo("""{"type":"string","maxLength":4}""");
    }

    [Test]
    public async Task Should_Keep_What_A_Member_Says_Beside_The_Reference()
    {
        await using var app = await Application.Start();
        var schemas = ( await app.Read("internal-v5") )["components"]!["schemas"]!;
        var plan = schemas["launchPlanned"]!["properties"]!;

        await plan["commander"]!.ToJsonString().Should().BeEqualTo("""{"description":"Who leads the flight.","allOf":[{"$ref":"#/components/schemas/pilot"}]}""");
        await plan["rank"]!["description"]!.GetValue<string>().Should().BeEqualTo("How it is ranked.");
        await plan["rank"]!["minimum"]!.GetValue<int>().Should().BeEqualTo(1);
        await plan["rank"]!["maximum"]!.GetValue<int>().Should().BeEqualTo(5);
        await plan["rank"]!["default"]!.GetValue<int>().Should().BeEqualTo(2);
        await plan["rank"]!["anyOf"]!.ToJsonString().Should().BeEqualTo("""[{"type":"null"},{"$ref":"#/components/schemas/rank"}]""");
        // What one member says is not said of the type.
        await schemas["rank"]!.ToJsonString().Should().BeEqualTo("""{"type":"integer"}""");
        await schemas["pilot"]!.AsObject().ContainsKey("description").Should().BeFalse();
        // A member that leads back to its own type.
        await schemas["step"]!["properties"]!["next"]!["description"]!.GetValue<string>().Should().BeEqualTo("What comes after it.");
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

        document = await app.Read("internal-v5");
        var station = new Station("Titusville");
        var pilot = new Pilot("Ada", station);
        var tug = new Vessel.Tug(new Vessel.Barge(80, station), new(null, null));
        var plan = new LaunchPlanned(
            PadCode.Create("39A"),
            null,
            LaunchWindow.Primary,
            null,
            pilot,
            null,
            [pilot],
            new Dictionary<string, Pilot> { ["left"] = pilot },
            tug,
            [tug, new Vessel.Barge(12.5, station)],
            tug,
            new Relay(new Relay(null)),
            Rank.First,
            Rank.Second,
            new("fuel", new("fly", null)),
            null,
            5,
            new(2026, 12, 28),
            ["windy"],
            null
        );
        await Matches("launchPlanned", plan).Should().BeTrue();
        await Matches("launchPlanned", plan with { Spare = plan.Pad, Fallback = LaunchWindow.Backup, Reserve = pilot, Rank = null, Previous = lost }).Should().BeTrue();
        // No delay, and a delay whose value is null, which the type allows itself.
        int? unknown = null;
        await Matches("launchPlanned", plan with { Delay = null }).Should().BeTrue();
        await Matches("launchPlanned", plan with { Delay = unknown }).Should().BeTrue();
        // The rule of the member, which its type doesn't have.
        await Matches("launchPlanned", plan with { Rank = (Rank)9 }).Should().BeFalse();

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

    private static string Key(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    // The names of the schemas a part of a document refers to, and of those they refer to.
    private static HashSet<string> Reached(JsonNode document, JsonNode? part)
    {
        var reached = new HashSet<string>();
        var next = new Queue<JsonNode?>([part]);
        while (next.TryDequeue(out var node))
        {
            foreach (var reference in References(node).Where(reached.Add)) next.Enqueue(document["components"]!["schemas"]![reference]!);
        }

        return reached;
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
