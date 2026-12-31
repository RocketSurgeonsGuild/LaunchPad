using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Corvus.Text.Json.Validator;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.OpenApi.Joints;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace OpenApi.Tests.Validation;

/// <summary>
///     A validator accepts what the pattern in the OpenAPI document accepts: the same values go through both, the document's read as ECMA-262 by
///     a JSON Schema validator.
/// </summary>
public partial class PublishedPatternTests
{
    // Digits, letters and white space outside ASCII, a line end after the value, a character that is two UTF-16 code units, and case.
    private static readonly string[] Values =
    [
        "", "1", "123", "1234", "12345", "\u0661\u0662\u0663", "\u0661\u0662\u0663\u0664", "\uFF11\uFF12\uFF13\uFF14", "123\n", "1234\n", "a", "abc", "abc\n", "abc\r", "abc\r\n", " abc", "ABC", "Abc",
        "\u00E9", "\u03B1\u03B2", "\u212A", "\uD83D\uDE00", "a\uD83D\uDE00", "a_1", "a-b", "a b", "a\u00A0b", "a\nb", "\u0085", "\uFEFF",
    ];

    [Test]
    [Arguments(nameof(Patterns.Digits), """^\d+$""")]
    [Arguments(nameof(Patterns.Letters), "^[a-z]+$")]
    [Arguments(nameof(Patterns.Anchored), """^\w+$""")]
    [Arguments(nameof(Patterns.Annotated), """^(?:\d{4})$""")]
    [Arguments(nameof(Patterns.OneCharacter), "^.$")]
    [Arguments(nameof(Patterns.Spaced), """^\S+\s\S+$""")]
    [Arguments(nameof(Patterns.Escaped), "^[\u00E9\uD83D\uDE00\u0085]$")]
    [Arguments(nameof(Patterns.EscapedInAttribute), "^[\u00E9\uD83D\uDE00\u0085]$")]
    public async Task Should_Accept_What_The_Published_Pattern_Accepts(string member, string pattern)
    {
        await using var app = await Start();
        var schema = await Schema(app, member);
        await schema["pattern"]!.GetValue<string>().Should().BeEqualTo(pattern);
        schema["$schema"] = "https://json-schema.org/draft/2020-12/schema";
        // Of its own, as Corvus keeps a compiled schema by its ID.
        schema["$id"] = $"https://launchpad.test/{Guid.NewGuid()}";
        var published = JsonSchema.FromText(schema.ToJsonString());

        var disagreements = new List<string>();
        foreach (var value in Values)
        {
            var accepted = await Accepts(app, member, value);
            if (accepted != published.Validate(JsonSerializer.Serialize(value))) disagreements.Add($"{( accepted ? "accepts" : "rejects" )} {JsonSerializer.Serialize(value)}");
        }

        await string.Join('\n', disagreements).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Check_A_Value_The_Way_It_Is_Published()
    {
        await using var app = await Start();

        await ( await Accepts(app, nameof(Patterns.Digits), "123") ).Should().BeTrue();
        await ( await Accepts(app, nameof(Patterns.Digits), "\u0661\u0662\u0663") ).Should().BeFalse();
        await ( await Accepts(app, nameof(Patterns.Annotated), "\u0661\u0662\u0663\u0664") ).Should().BeFalse();
        await ( await Accepts(app, nameof(Patterns.Letters), "abc\n") ).Should().BeFalse();
        // One character, though .NET counts two.
        await ( await Accepts(app, nameof(Patterns.OneCharacter), "\uD83D\uDE00") ).Should().BeTrue();
    }

    // The rule is checked as .NET does, and the document says nothing of it, not even what ASP.NET Core copies from a [RegularExpression].
    [Test]
    [Arguments(nameof(Patterns.AnyCase), "ABC", "abd")]
    [Arguments(nameof(Patterns.Greek), "\u03B1\u03B2", "ab")]
    [Arguments(nameof(Patterns.AnnotatedAnyCase), "ABC", "abd")]
    [Arguments(nameof(Patterns.GivenARegex), "ABC", "abd")]
    public async Task Should_Leave_A_Pattern_ECMA_262_Cant_Express_Out_Of_The_Schema(string member, string accepted, string rejected)
    {
        await using var app = await Start();

        await ( await Schema(app, member) )["pattern"].Should().BeNull();
        await ( await Accepts(app, member, accepted) ).Should().BeTrue();
        await ( await Accepts(app, member, rejected) ).Should().BeFalse();
    }

    private static async Task<bool> Accepts(WebApplication app, string member, string value)
    {
        var patterns = new Patterns();
        typeof(Patterns).GetProperty(member)!.SetValue(patterns, value);
        return ( await app.Services.GetRequiredService<IValidator<Patterns>>().ValidateAsync(patterns, CancellationToken.None) ).IsValid;
    }

    private static async Task<JsonObject> Schema(WebApplication app, string member)
    {
        using var client = app.GetTestClient();
        var document = JsonNode.Parse(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), CancellationToken.None))!;
        return document["components"]!["schemas"]![nameof(Patterns)]!["properties"]![JsonNamingPolicy.CamelCase.ConvertName(member)]!.DeepClone().AsObject();
    }

    private static async Task<WebApplication> Start()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOpenApi();
        builder.Services.AddOpenApiTestsValidators();
        new ValidationOpenApiJoint().Register(
            await JointContext.Create(),
            builder.Services
        );
        var app = builder.Build();
        app.MapOpenApi();
        app.MapPost("/patterns", (Patterns patterns) => TypedResults.Ok(patterns));
        await app.StartAsync();
        return app;
    }

    // Each member is null but the one a test sets, and a rule accepts null.
    [Validate]
    public sealed partial class Patterns
    {
        [Matches(@"^\d+$")]
        public string? Digits { get; set; }

        public string? Letters { get; set; }

        [Matches(@"\A\w+\z")]
        public string? Anchored { get; set; }

        [System.ComponentModel.DataAnnotations.RegularExpression(@"\d{4}")]
        public string? Annotated { get; set; }

        [Matches("^.$")]
        public string? OneCharacter { get; set; }

        public string? Spaced { get; set; }

        // Each of C#'s ways to write a character by its number, one that takes two UTF-16 code units and one that can't be seen among them.
        public string? Escaped { get; set; }

        [Matches("^[\u00E9\U0001F600\x85]$")]
        public string? EscapedInAttribute { get; set; }

        // ECMA-262 can't express these (LPAD3113, which the project turns off).
        [Matches("(?i)^abc$")]
        public string? AnyCase { get; set; }

        public string? Greek { get; set; }

        [System.ComponentModel.DataAnnotations.RegularExpression("(?i)abc")]
        public string? AnnotatedAnyCase { get; set; }

        // No schema states a Regex the application passes.
        public string? GivenARegex { get; set; }

        [GeneratedRegex("^abc$", RegexOptions.IgnoreCase)]
        private static partial Regex Abc { get; }

        [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
        private static void Validate(IValidationBuilder<Patterns> v)
        {
            v.Ensure(x => x.Letters).Matches("^[a-z]+$");
            v.Ensure(x => x.Spaced).Matches(@"^\S+\s\S+$");
            v.Ensure(x => x.Escaped).Matches("^[\u00E9\U0001F600\x85]$");
            v.Ensure(x => x.Greek).Matches(@"^\p{IsGreek}+$");
            v.Ensure(x => x.GivenARegex).Matches(Abc);
        }
    }
}
