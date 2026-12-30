using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using Corvus.Text.Json.Validator;

using Joinery.Dovetail;

using Keryx;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.OpenApi.Joints;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using ValidationRuleAttribute = Rocket.Surgery.LaunchPad.Validation.Rules.ValidationRuleAttribute;

namespace OpenApi.Tests.Validation;

/// <summary>
///     What the OpenAPI document says of each validation rule there is, found by its <c>[ValidationRule]</c>: a rule is among <see cref="Stated" />,
///     whose values go to LaunchPad and to the published schema, or among <see cref="NotStated" />, with the reason.
/// </summary>
public partial class PublishedRuleTests
{
    /// <summary>The members of <see cref="AttributeRules" /> that carry a rule, with values it accepts and values it rejects, as JSON.</summary>
    private static readonly Case[] Stated =
    [
        new("NotNull", nameof(IRules.NotNull), ["\"a\"", "\"\""], ["null", null]),
        new("NotEmpty", nameof(IRules.NotEmpty), ["\"a\""], ["\"\"", "null", null]),
        new("NotEmpty", nameof(IRules.NotEmptyItems), ["[1]"], ["[]", "null", null]),
        new("MinLength", nameof(IRules.MinLength), ["\"abc\"", "null", null], ["\"ab\""]),
        new("MinLength", nameof(IRules.MinLengthItems), ["[1,2,3]"], ["[1,2]"]),
        new("MaxLength", nameof(IRules.MaxLength), ["\"abc\"", "null", null], ["\"abcd\""]),
        new("MaxLength", nameof(IRules.MaxLengthItems), ["[1,2,3]"], ["[1,2,3,4]"]),
        new("MaxLength", nameof(IRules.MaxLengthNone), ["\"\""], ["\"a\""]),
        new("Length", nameof(IRules.Length), ["\"ab\"", "\"abcd\"", "null", null], ["\"a\"", "\"abcde\""]),
        new("Length", nameof(IRules.LengthItems), ["[1,2]", "[1,2,3,4]"], ["[1]", "[1,2,3,4,5]"]),
        new("InclusiveBetween", nameof(IRules.InclusiveBetween), ["1", "5", "null", null], ["0", "6"]),
        new("ExclusiveBetween", nameof(IRules.ExclusiveBetween), ["2", "4", "null", null], ["1", "5"]),
        new("GreaterThan", nameof(IRules.GreaterThan), ["2", "null", null], ["1", "0"]),
        new("GreaterThanOrEqualTo", nameof(IRules.GreaterThanOrEqualTo), ["1", "2", "null", null], ["0"]),
        new("LessThan", nameof(IRules.LessThan), ["4", "-1", "null", null], ["5", "6"]),
        new("LessThan", nameof(IRules.LessThanFraction), ["0.24", "null"], ["0.25", "0.26"]),
        // Next to each other, and the same number once they are a double.
        new("LessThan", nameof(IRules.LessThanLarge), ["9007199254740992"], ["9007199254740993"]),
        new("LessThanOrEqualTo", nameof(IRules.LessThanOrEqualTo), ["5", "null", null], ["6"]),
        new("Matches", nameof(IRules.Matches), ["\"a\\fb\"", "null", null], ["\"afb\"", "\"ab\""]),
        new("EmailAddress", nameof(IRules.EmailAddress), ["\"ada@example.com\"", "null", null], ["\"ada\"", "\"ada@\""]),
        new("Url", nameof(IRules.Url), ["\"https://example.com/a\"", "null", null], ["\"/relative\"", "\"example.com\""]),
    ];

    /// <summary>The rules no document states, and why.</summary>
    private static readonly Dictionary<string, string> NotStated = new(StringComparer.Ordinal)
    {
        ["Null"] = "A member a client has to leave out keeps the type its answers have.",
        ["Empty"] = "What is empty depends on the member's type in C#: white space, no items, 0 or a zero GUID.",
        ["NotDefault"] = "Only the member's type in C# says what its default is.",
        ["Equal"] = "A schema with one value (an enum) makes the generators of clients write a type for it, and only the serializer knows how a value that isn't a number or a string is written.",
        ["NotEqual"] = "It needs a not, which the generators of clients don't read, and only the serializer knows how a value that isn't a number or a string is written.",
        ["IsInEnum"] = "The schema of the enumeration lists its values.",
        ["PrecisionScale"] = "multipleOf is the only word for it, and a validator that divides binary floating point numbers rejects values that fit.",
    };

    [Test]
    public async Task Should_Know_Every_Rule()
    {
        var rules = typeof(Rule)
                   .Assembly.GetExportedTypes()
                   .Where(static it => it.GetCustomAttribute<ValidationRuleAttribute>() is { })
                   .Select(static it => it.Name[..^nameof(Attribute).Length])
                   .Concat(
                        typeof(MemberRulesExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(static it => it.GetCustomAttribute<ValidationRuleAttribute>() is { }).Select(static it => it.Name)
                    )
                   .Distinct(StringComparer.Ordinal);

        // A new rule fails here: state it in SchemaRules and in ValidationOpenApiSchemaTransformer and add its values to Stated, or say why not in NotStated.
        await rules.Order(StringComparer.Ordinal).Should().BeEquivalentTo(Stated.Select(static it => it.Rule).Distinct(StringComparer.Ordinal).Concat(NotStated.Keys).Order(StringComparer.Ordinal), CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(nameof(AttributeRules))]
    [Arguments(nameof(FunctionRules))]
    public async Task Should_Accept_What_The_Schema_Accepts(string type)
    {
        await using var app = await Start();
        var schema = await Schema(app, "/openapi/v1.json", type);
        var disagreements = new List<string>();
        foreach (var it in Stated)
        {
            var published = Published(schema, it.Member);
            foreach (var (value, expected) in it.Accepted.Select(static value => (value, true)).Concat(it.Rejected.Select(static value => (value, false))))
            {
                var json = value is null ? "{}" : $$"""{"{{JsonNamingPolicy.CamelCase.ConvertName(it.Member)}}":{{value}}}""";
                var accepted = type == nameof(AttributeRules) ? await Accepts<AttributeRules>(app, json, it.Member) : await Accepts<FunctionRules>(app, json, it.Member);
                if (accepted != expected) disagreements.Add($"LaunchPad {( accepted ? "accepts" : "rejects" )} {it.Member} {json}");
                if (published.Validate(json) != expected) disagreements.Add($"The schema {( expected ? "rejects" : "accepts" )} {it.Member} {json}");
            }
        }

        await string.Join('\n', disagreements).Should().BeEmpty();
    }

    // An attribute reaches the document from the API generators, where a generated operation reads the type, and from the manifest of its
    // validator. A Validate function has the manifest alone.
    [Test]
    public async Task Should_State_A_Rule_The_Same_Whichever_Way_It_Is_Declared_And_Read()
    {
        await using var app = await Start();
        await using var generated = await Start(validation: false);
        var attributes = await Schema(app, "/openapi/v1.json", nameof(AttributeRules));
        var functions = await Schema(app, "/openapi/v1.json", nameof(FunctionRules));
        var operation = await Schema(generated, "/openapi/internal.json", nameof(AttributeRules));

        foreach (var member in Stated.Select(static it => it.Member).Concat([nameof(IRules.PrecisionScale), nameof(IRules.NotEqual)]))
        {
            var expected = Text(attributes, member);
            await Text(functions, member).Should().BeEqualTo(expected);
            await Text(operation, member).Should().BeEqualTo(expected);
        }
    }

    private static string Text(JsonObject schema, string member) => $"{member}: {Property(schema, member).ToJsonString()} {( IsRequired(schema, member) ? "required" : "optional" )}";

    private static JsonNode Property(JsonObject schema, string member) => schema["properties"]![JsonNamingPolicy.CamelCase.ConvertName(member)]!;

    private static bool IsRequired(JsonObject schema, string member) => schema["required"]?.AsArray().Any(it => it!.GetValue<string>() == JsonNamingPolicy.CamelCase.ConvertName(member)) is true;

    // The member alone, as the others are about values this one doesn't have.
    private static JsonSchema Published(JsonObject schema, string member)
    {
        var name = JsonNamingPolicy.CamelCase.ConvertName(member);
        var alone = new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            // Of its own, as Corvus keeps a compiled schema by its ID.
            ["$id"] = $"https://launchpad.test/{Guid.NewGuid()}",
            ["type"] = "object",
            ["properties"] = new JsonObject { [name] = Property(schema, member).DeepClone() },
        };
        if (IsRequired(schema, member)) alone["required"] = new JsonArray(name);
        return JsonSchema.FromText(alone.ToJsonString(), options: new(allowFileSystemAndHttpResolution: false, alwaysAssertFormat: true));
    }

    private static async Task<bool> Accepts<T>(WebApplication app, string json, string member)
    {
        var value = JsonSerializer.Deserialize<T>(json, JsonSerializerOptions.Web)!;
        var result = await app.Services.GetRequiredService<IValidator<T>>().ValidateAsync(value, CancellationToken.None);
        return result.Errors.All(it => it.Path != member);
    }

    private static async Task<JsonObject> Schema(WebApplication app, string document, string type)
    {
        using var client = app.GetTestClient();
        var parsed = JsonNode.Parse(await client.GetStringAsync(new Uri(document, UriKind.Relative), CancellationToken.None))!;
        return parsed["components"]!["schemas"]![type]!.DeepClone().AsObject();
    }

    private static async Task<WebApplication> Start(bool validation = true)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOpenApi();
        builder.Services.AddOpenApi("internal");
        if (validation)
        {
            builder.Services.AddOpenApiTestsValidators();
            new ValidationOpenApiJoint().Register(
                await DovetailContext.FromAsync(DovetailContextBuilder.Create([], new Dictionary<object, object>(), [])),
                builder.Services
            );
        }

        var app = builder.Build();
        app.MapOpenApi();
        app.MapPost("/attributes", (AttributeRules rules) => TypedResults.Ok(rules));
        app.MapPost("/functions", (FunctionRules rules) => TypedResults.Ok(rules));
        app.MapRuleEndpoints();
        await app.StartAsync();
        return app;
    }

    private sealed record Case(string Rule, string Member, string?[] Accepted, string?[] Rejected);

    /// <summary>The members both ways of declaring a rule have.</summary>
    public interface IRules
    {
        string? NotNull { get; }
        string? NotEmpty { get; }
        List<int>? NotEmptyItems { get; }
        string? MinLength { get; }
        List<int>? MinLengthItems { get; }
        string? MaxLength { get; }
        List<int>? MaxLengthItems { get; }
        string? MaxLengthNone { get; }
        string? Length { get; }
        List<int>? LengthItems { get; }
        int? InclusiveBetween { get; }
        int? ExclusiveBetween { get; }
        int? GreaterThan { get; }
        int? GreaterThanOrEqualTo { get; }
        int? LessThan { get; }
        double? LessThanFraction { get; }
        long? LessThanLarge { get; }
        int? LessThanOrEqualTo { get; }
        string? Matches { get; }
        string? EmailAddress { get; }
        string? Url { get; }
        decimal? PrecisionScale { get; }
        int? NotEqual { get; }
    }
}

[Validate]
public sealed record AttributeRules : PublishedRuleTests.IRules, IRequest<RulesAnswer>
{
    // The repository's global usings make [NotNull] the nullable analysis attribute: the rule is named in full.
    [Rocket.Surgery.LaunchPad.Validation.Rules.NotNull]
    public string? NotNull { get; init; }

    [NotEmpty] public string? NotEmpty { get; init; }
    [NotEmpty] public List<int>? NotEmptyItems { get; init; }
    [MinLength(3)] public string? MinLength { get; init; }
    [MinLength(3)] public List<int>? MinLengthItems { get; init; }
    [MaxLength(3)] public string? MaxLength { get; init; }
    [MaxLength(3)] public List<int>? MaxLengthItems { get; init; }
    [MaxLength(0)] public string? MaxLengthNone { get; init; }
    [Length(2, 4)] public string? Length { get; init; }
    [Length(2, 4)] public List<int>? LengthItems { get; init; }
    [InclusiveBetween(1, 5)] public int? InclusiveBetween { get; init; }
    [ExclusiveBetween(1, 5)] public int? ExclusiveBetween { get; init; }
    [GreaterThan(1)] public int? GreaterThan { get; init; }
    [GreaterThanOrEqualTo(1)] public int? GreaterThanOrEqualTo { get; init; }
    [LessThan(5)] public int? LessThan { get; init; }
    [LessThan(0.25)] public double? LessThanFraction { get; init; }
    [LessThan(9007199254740993)] public long? LessThanLarge { get; init; }
    [LessThanOrEqualTo(5)] public int? LessThanOrEqualTo { get; init; }
    [Matches("^a\fb$")] public string? Matches { get; init; }
    [EmailAddress] public string? EmailAddress { get; init; }
    [Url] public string? Url { get; init; }
    [PrecisionScale(5, 2)] public decimal? PrecisionScale { get; init; }
    [NotEqual(3)] public int? NotEqual { get; init; }
}

public sealed record RulesRead(bool Done);

public readonly union RulesAnswer(RulesRead, UnprocessableEntity);

public static partial class ReadRules
{
    private static RulesAnswer Handle(AttributeRules request) => new RulesRead(true);
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(AttributeRules))]
[JsonSerializable(typeof(RulesRead))]
internal sealed partial class RulesJsonContext : JsonSerializerContext;

[Operation<AttributeRules>(Route = "generated", Verb = "POST")]
public static partial class RuleEndpoints;

public sealed partial record FunctionRules : PublishedRuleTests.IRules
{
    private const int Shortest = 0b10;
    private const int Longest = Shortest + 2;
    private const string FormFeed = "^a\fb$";

    public string? NotNull { get; init; }
    public string? NotEmpty { get; init; }
    public List<int>? NotEmptyItems { get; init; }
    public string? MinLength { get; init; }
    public List<int>? MinLengthItems { get; init; }
    public string? MaxLength { get; init; }
    public List<int>? MaxLengthItems { get; init; }
    public string? MaxLengthNone { get; init; }
    public string? Length { get; init; }
    public List<int>? LengthItems { get; init; }
    public int? InclusiveBetween { get; init; }
    public int? ExclusiveBetween { get; init; }
    public int? GreaterThan { get; init; }
    public int? GreaterThanOrEqualTo { get; init; }
    public int? LessThan { get; init; }
    public double? LessThanFraction { get; init; }
    public long? LessThanLarge { get; init; }
    public int? LessThanOrEqualTo { get; init; }
    public string? Matches { get; init; }
    public string? EmailAddress { get; init; }
    public string? Url { get; init; }
    public decimal? PrecisionScale { get; init; }
    public int? NotEqual { get; init; }

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<FunctionRules> v)
    {
        v.Ensure(x => x.NotNull).NotNull();
        v.Ensure(x => x.NotEmpty).NotEmpty();
        v.Ensure(x => x.NotEmptyItems).NotEmpty();
        v.Ensure(x => x.MinLength).MinLength(3);
        v.Ensure(x => x.MinLengthItems).MinLength(3);
        v.Ensure(x => x.MaxLength).MaxLength(3);
        v.Ensure(x => x.MaxLengthItems).MaxLength(3);
        v.Ensure(x => x.MaxLengthNone).MaxLength(0);
        // The constants of the application, by their names, and numbers as C# lets one write them.
        v.Ensure(x => x.Length).Length(Shortest, Longest);
        v.Ensure(x => x.LengthItems).Length(0x2, 4);
        v.Ensure(x => x.InclusiveBetween).InclusiveBetween(1, 5);
        v.Ensure(x => x.ExclusiveBetween).ExclusiveBetween(1, 5);
        v.Ensure(x => x.GreaterThan).GreaterThan(1);
        v.Ensure(x => x.GreaterThanOrEqualTo).GreaterThanOrEqualTo(1);
        v.Ensure(x => x.LessThan).LessThan(5);
        v.Ensure(x => x.LessThanFraction).LessThan(.250);
        v.Ensure(x => x.LessThanLarge).LessThan(9_007_199_254_740_993L);
        v.Ensure(x => x.LessThanOrEqualTo).LessThanOrEqualTo(5);
        v.Ensure(x => x.Matches).Matches(FormFeed);
        v.Ensure(x => x.EmailAddress).EmailAddress();
        v.Ensure(x => x.Url).Url();
        v.Ensure(x => x.PrecisionScale).PrecisionScale(5, 2);
        v.Ensure(x => x.NotEqual).NotEqual(3);
    }
}
