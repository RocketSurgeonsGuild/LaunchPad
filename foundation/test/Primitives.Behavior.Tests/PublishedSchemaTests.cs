using System.Text.Json;
using System.Text.Json.Nodes;

using Bielu.AspNetCore.AsyncApi.Extensions;

using ByteBard.AsyncAPI.Models;

using Corvus.Text.Json.Validator;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Primitives.Generated;

using static Primitives.Behavior.Tests.PrimitiveAssert;

namespace Primitives.Behavior.Tests;

/// <summary>
///     A domain primitive accepts what its schema in the OpenAPI document accepts: the same JSON is read by the domain primitive, as a request
///     body is, and checked against the schema by a JSON Schema validator, which reads a pattern as ECMA-262. The AsyncAPI documents of events
///     say the same of it, so each case runs against a document of either kind.
/// </summary>
public class PublishedSchemaTests
{
    // One type of each primitive kind; Should_Cover_Every_Kind fails for a kind that is not here.
    private static readonly Dictionary<string, Type> Kinds = new(StringComparer.Ordinal)
    {
        ["Age"] = typeof(PersonAge),
        ["BirthDate"] = typeof(CustomerBirthDate),
        ["BusinessDate"] = typeof(WorkDay),
        ["CountryCode"] = typeof(Country),
        ["CurrencyCode"] = typeof(Currency),
        ["DateRange"] = typeof(Stay),
        ["Discount"] = typeof(SeasonalDiscount),
        ["Distance"] = typeof(TripDistance),
        ["Email"] = typeof(EmailAddress),
        ["ExpirationDate"] = typeof(CreditCardExpiration),
        ["FiscalYear"] = typeof(CompanyFiscalYear),
        ["Height"] = typeof(BodyHeight),
        ["HexColor"] = typeof(ThemeColor),
        ["IBAN"] = typeof(BankAccount),
        ["IPAddress"] = typeof(ClientIp),
        ["ISBN"] = typeof(BookIsbn),
        ["LanguageCode"] = typeof(Language),
        ["Latitude"] = typeof(Latitude),
        ["Longitude"] = typeof(Longitude),
        ["MacAddress"] = typeof(DeviceMac),
        ["Money"] = typeof(Cash),
        ["Month"] = typeof(MonthOfYear),
        ["PasswordHash"] = typeof(PasswordHashValue),
        ["Percentage"] = typeof(CompletionRate),
        ["Phone"] = typeof(PhoneNumber),
        ["Price"] = typeof(UnitPrice),
        ["Quantity"] = typeof(ItemCount),
        ["Quarter"] = typeof(QuarterOfYear),
        ["Rating"] = typeof(MovieRating),
        ["Score"] = typeof(ExamScore),
        ["Slug"] = typeof(ArticleSlug),
        ["TaxRate"] = typeof(SalesTaxRate),
        ["Temperature"] = typeof(Celsius),
        ["TimeRange"] = typeof(WorkShiftTime),
        ["Url"] = typeof(Website),
        ["Username"] = typeof(UserName),
        ["VIN"] = typeof(VehicleVin),
        ["Week"] = typeof(IsoWeek),
        ["Weight"] = typeof(BodyWeight),
    };

    private static readonly string[] Texts =
    [
        "", " ", "a", "abc", "ABC", "Abc", "abc\n", "abc\r", " abc ", "a b", "a-b", "a_b", "a.b", "a--b", "-a", "\u00E9", "\u03B1\u03B2", "\u212Abc", "\uD83D\uDE00", "\uFF21\uFF22", "\u0131\u0131",
        "1", "12", "123", "1234567890", "\u0661", "\u0661\u0662\u0663", "\uFF11\uFF12", "1\n", "#fff", "#FFF", "#FFFFFF", "#FFFFFF80", "#GGG", "#12345", "#\uFF11\uFF12\uFF13", "#FFF\n",
        "ada@example.com", "ada@example.com\n", "ada@", "@example.com", "ada@ex ample.com", "ad\u00E1@example.com", "ada@-example.com", "ada@example",
        "+14155552671", "+14155552671\n", "4155552671", "+0123", "+1\u0662\u0663\u0664\u0665\u0666", "+1", "+1234567890123456",
        "https://example.com/a?b=1", "http://example.com", "/relative", "https://exa mple.com", "https://example.com\n",
        "US", "us", "XX", "USD", "usd", "XXY", "en", "EN", "e\u0131", "eng", "U\u0405",
        "127.0.0.1", "256.0.0.1", "1.2.3", "::1", "::", "2001:db8::1", "2001:db8::g", "1::2::3", "\u0661.\u0661.\u0661.\u0661", "127.0.0.1\n",
        "00:1A:2B:3C:4D:5E", "00-1A-2B-3C-4D-5E", "00:1A:2B:3C:4D", "0\u0661:1A:2B:3C:4D:5E", "00:1a:2b:3c:4d:5e",
        "GB82WEST12345698765432", "GB82WEST1234569876543", "GB8\u0662WEST12345698765432", "GB82 WEST 1234 5698 7654 32",
        "978-0-306-40615-7", "9780306406157", "0-306-40615-2", "ISBN 0-306-40615-2", "080442957X", "97803064061", "97803064\u0660\u0661\u0665\u0667",
        "1HGCM82633A004352", "1HGCM82633A00435O", "1HGCM82633A00435", "1HGCM82633A00435\u0662",
        "2024-01-31", "2024-02-30", "1990-05-17", "0999-01-01", "2999-12-31", "2024-01-31T10:00:00Z", "10:00:00", "2024-1-1",
        "$2a$12$R9h/cIPz0gi.URNNX3kh2OPST9/PgBkqquzi.Ss7KIUgO2t0jWMUW", new string('a', 50), new string('a', 51), new string('a', 200), new string('a', 201), new string('a', 4097),
    ];

    // As they are written in JSON, to keep the ones no .NET number holds.
    private static readonly string[] Others =
    [
        "true", "[]", "{}", "-1", "0", "1", "4", "5", "6", "12", "13", "53", "54", "90", "91", "-90", "-90.5", "100", "100.5", "101", "150", "151", "180", "180.01", "300", "1000", "1001", "1899", "1900", "2000", "2024", "2100",
        "2101", "-273.15", "-273.16", "-300", "0.1", "0.123", "4.55", "4.555", "2147483647", "2147483648", "-2147483649", "1e3", "1e40", "1.0",
        """{"amount":10,"currency":"USD"}""", """{"amount":10}""", """{"amount":10,"currency":"XXY"}""", """{"amount":10,"currency":"US\u0405"}""", """{"amount":"x","currency":"USD"}""", """{"currency":"USD"}""",
        """{"start":"2024-01-01","end":"2024-01-31"}""", """{"start":"2024-01-31","end":"2024-01-01"}""", """{"start":"2024-01-01"}""", """{"start":"2024-02-30","end":"2024-03-01"}""",
        """{"start":"09:00:00","end":"17:00:00"}""", """{"start":"17:00:00","end":"09:00:00"}""", """{"start":"25:00:00","end":"17:00:00"}""",
    ];

    private static readonly string[] Numbers =
    [
        "Age", "Discount", "Distance", "FiscalYear", "Height", "Latitude", "Longitude", "Month", "Percentage", "Price", "Quantity", "Quarter", "Rating", "Score", "TaxRate", "Temperature", "Week", "Weight",
    ];

    // The rules a schema doesn't state, which reject values it accepts. A pattern is never one of them.
    private static readonly (string[] Kinds, Func<string, bool> Rejects)[] Unstated =
    [
        // the ISO lists: a document has the length only
        (["CountryCode", "CurrencyCode"], static _ => true),
        (["Money"], static json => json.Contains("XXY", StringComparison.Ordinal) || json.Contains(@"\u0405", StringComparison.Ordinal)),
        // the check digits
        (["IBAN"], static json => json is "\"GB82WEST1234569876543\""),
        // a date against today, and an end before its start
        (["BirthDate"], static json => json is "\"0999-01-01\"" or "\"2999-12-31\""),
        (["ExpirationDate"], static json => json is "\"2024-01-31\"" or "\"1990-05-17\"" or "\"0999-01-01\""),
        (["DateRange"], static json => json is """{"start":"2024-01-31","end":"2024-01-01"}"""),
        // white space only
        (["PasswordHash"], static json => json is "\" \""),
        // the digits after the decimal point
        (["Rating"], static json => json is "0.123" or "4.555"),
        // ASP.NET Core reads a number from a text too, and the bounds of a schema are for numbers
        (Numbers, static json => json.StartsWith('"')),
        // JSON Schema counts 1.0 and 1e3 as integers and has no largest number
        (Numbers, static json => json is "1.0" or "1e3" or "1e40"),
    ];

    [Test]
    public async Task Should_Cover_Every_Kind()
    {
        // The attributes the generator writes into this assembly, but for the ones that hold any value.
        var kinds = typeof(PublishedSchemaTests)
                   .Assembly
                   .GetTypes()
                   .Where(static z => !z.IsAbstract && z.IsSubclassOf(typeof(Rocket.Surgery.LaunchPad.Primitives.PrimitiveAttribute)))
                   .Select(static z => z.Name.Split("Attribute")[0])
                   .Except(["StringPrimitive", "NumericPrimitive", "DatePrimitive", "StrongId", "SmartEnum", "ValueObject"]);

        await kinds.Should().BeEquivalentTo(Kinds.Keys);
    }

    [Test]
    [Arguments(Document.OpenApi)]
    [Arguments(Document.AsyncApi)]
    public async Task Should_Accept_What_The_Schema_Of_A_Kind_Accepts(Document document)
    {
        var unexplained = ( await Disagreements(Kinds.Values, document) )
           .Where(
                static z =>
                {
                    var kind = Kinds.Single(k => k.Value == z.Type).Key;
                    return z.IsAccepted
                        // A time that is missing from a range is midnight, though the schema requires it.
                        ? kind != "TimeRange" || !z.Json.StartsWith('{')
                        : !Unstated.Any(rule => rule.Kinds.Contains(kind) && rule.Rejects(z.Json));
                }
            );

        await string.Join('\n', unexplained).Should().BeEmpty();
    }

    // The patterns an application writes: .NET and ECMA-262 read these differently, and the published meaning is the one that is checked.
    [Test]
    [Arguments(Document.OpenApi)]
    [Arguments(Document.AsyncApi)]
    public async Task Should_Accept_What_The_Schema_Of_A_Pattern_Accepts(Document document)
    {
        var disagreements = await Disagreements([typeof(DigitsOnly), typeof(LettersOnly), typeof(OneCharacter), typeof(Identifier), typeof(GeneratedDigits), typeof(ProductCode), typeof(Word)], document);
        await string.Join('\n', disagreements).Should().BeEmpty();

        await Accepts<DigitsOnly, string>("123");
        await Rejects<DigitsOnly, string>("\u0661\u0662\u0663", "FORMAT");
        await Accepts<LettersOnly, string>("abc");
        await Rejects<LettersOnly, string>("abc\n", "FORMAT");
        // One character, though .NET counts two.
        await Accepts<OneCharacter, string>("\uD83D\uDE00");
    }

    // LaunchPad checks a pattern ECMA-262 can't express as .NET does, and the document leaves it out rather than state another.
    [Test]
    [Arguments(Document.OpenApi)]
    [Arguments(Document.AsyncApi)]
    public async Task Should_Leave_A_Pattern_ECMA_262_Cant_Express_Out_Of_The_Schema(Document document)
    {
        await Accepts<AbcInAnyCase, string>("ABC");
        await Rejects<AbcInAnyCase, string>("abd", "FORMAT");
        await Accepts<GreekLetters, string>("\u03B1\u03B2");
        await Rejects<GreekLetters, string>("ab", "FORMAT");

        await using var app = await Start([typeof(AbcInAnyCase), typeof(GreekLetters)], document);
        var schemas = await Schemas(app, document);
        foreach (var name in (string[])[nameof(AbcInAnyCase), nameof(GreekLetters)])
        {
            await schemas[name]!["type"]!.GetValue<string>().Should().BeEqualTo("string");
            await schemas[name]!["pattern"].Should().BeNull();
            await schemas[name]!["allOf"].Should().BeNull();
        }

        // It accepts every value LaunchPad does.
        await ( await Disagreements([typeof(AbcInAnyCase), typeof(GreekLetters)], document) ).Where(static z => z.IsAccepted).Should().BeEmpty();
    }

    private static async Task<List<Disagreement>> Disagreements(IEnumerable<Type> primitives, Document document)
    {
        var types = primitives.ToArray();
        await using var app = await Start(types, document);
        var options = app.Services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        var published = await Schemas(app, document);

        // One schema that holds the components, with a property for each domain primitive, as each schema is compiled.
        var schema = JsonSchema.FromText(
            new JsonObject
            {
                ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
                // Of its own, as Corvus keeps a compiled schema by its ID.
                ["$id"] = $"https://launchpad.test/{Guid.NewGuid()}",
                ["components"] = new JsonObject { ["schemas"] = published.DeepClone(), },
                ["properties"] = new JsonObject(types.Select(static z => KeyValuePair.Create(z.Name, (JsonNode?)new JsonObject { ["$ref"] = "#/components/schemas/" + z.Name, }))),
            }.ToJsonString(),
            options: new JsonSchema.Options(allowFileSystemAndHttpResolution: false, alwaysAssertFormat: true)
        );

        var disagreements = new List<Disagreement>();
        foreach (var type in types)
        {
            foreach (var json in Texts.Select(static z => JsonSerializer.Serialize(z)).Concat(Others))
            {
                var written = Written(type, json, options);
                // The document describes a value as it is written, after the normalizations.
                if (schema.Validate($$"""{"{{type.Name}}":{{written ?? json}}}""") == written is not null) continue;
                disagreements.Add(new(type, json, written is not null));
            }
        }

        return disagreements;
    }

    private static async Task<JsonNode> Schemas(WebApplication app, Document kind)
    {
        using var client = app.GetTestClient();
        var path = kind == Document.OpenApi ? "/openapi/v1.json" : "/asyncapi/primitives.json";
        var document = JsonNode.Parse(await client.GetStringAsync(new Uri(path, UriKind.Relative), CancellationToken.None))!;
        return document["components"]!["schemas"]!;
    }

    // What the domain primitive writes for the value it reads; null when it rejects it.
    private static string? Written(Type type, string json, JsonSerializerOptions options)
    {
        try
        {
            return JsonSerializer.Deserialize(json, type, options) is { } value ? JsonSerializer.Serialize(value, type, options) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // An application with the joint of the AsyncAPI template, and a document that has the schema of each domain primitive by its name, as an
    // event with a member of it would.
    private static async Task<WebApplication> StartEvents(Type[] types)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAsyncApi(
            "primitives",
            options => options.AddDocumentTransformer(
                async (document, context, cancellationToken) =>
                {
                    document.Components ??= new();
                    document.Components.Schemas ??= new Dictionary<string, AsyncApiMultiFormatSchema>(StringComparer.Ordinal);
                    foreach (var type in types)
                    {
                        document.Components.Schemas[type.Name] = new() { Schema = await context.GetOrCreateSchemaAsync(type, cancellationToken) };
                    }
                }
            )
        );
        new LaunchPadPrimitivesAsyncApiJoint().Register(await JointContext.Create(), builder.Services);
        var app = builder.Build();
        app.MapAsyncApi("/asyncapi/{documentName}.json");
        await app.StartAsync();
        return app;
    }

    // An application with the joint of the OpenAPI template, and an endpoint that answers with each domain primitive.
    private static async Task<WebApplication> Start(Type[] types, Document document)
    {
        if (document == Document.AsyncApi) return await StartEvents(types);
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOpenApi();
        new LaunchPadPrimitivesOpenApiJoint().Register(
            await JointContext.Create(),
            builder.Services
        );
        var app = builder.Build();
        app.MapOpenApi();
        foreach (var type in types)
        {
            app.MapGet("/" + type.Name, static () => Results.Ok()).WithMetadata(new ProducesResponseTypeMetadata(200, type, ["application/json"]));
        }

        await app.StartAsync();
        return app;
    }

    /// <summary>The kind of document a schema is read from.</summary>
    public enum Document { OpenApi, AsyncApi }

    // A value the domain primitive accepts and its schema rejects, or the other way around.
    private sealed record Disagreement(Type Type, string Json, bool IsAccepted)
    {
        public override string ToString() => $"{Type.Name} {( IsAccepted ? "accepts" : "rejects" )} {Json}";
    }
}
