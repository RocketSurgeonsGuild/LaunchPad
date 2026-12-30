using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Joinery.Dovetail;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.OpenApi.Joints;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.AspNetCore;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace OpenApi.Tests.Validation;

public partial class ValidationOpenApiSchemaTransformerTests
{
    // Rules from attributes, from a function, from a base class and from an interface, all in the one schema; the conditional rule, the
    // warning and the rule that compares two members are left out.
    [Test]
    public async Task Describes_The_Rules_In_The_Schema()
    {
        await using var app = await Start();
        using var client = app.GetTestClient();

        var document = JsonNode.Parse(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), CancellationToken.None))!;
        var schema = document["components"]!["schemas"]![nameof(Launcher)]!;

        await Verify(schema.ToJsonString(new() { WriteIndented = true, }));
    }

    [Test]
    [Arguments("code", "minLength", "3")]
    [Arguments("code", "maxLength", "8")]
    [Arguments("crews", "minItems", "2")]
    [Arguments("crews", "maxItems", "4")]
    [Arguments("stages", "minItems", "1")]
    [Arguments("stages", "maxItems", "5")]
    [Arguments("angle", "exclusiveMinimum", "0")]
    [Arguments("angle", "exclusiveMaximum", "90")]
    [Arguments("payload", "minimum", "10")]
    [Arguments("payload", "exclusiveMaximum", "500")]
    public async Task Describes_The_Limits_Of_A_Member(string member, string keyword, string limit)
    {
        await using var app = await Start();
        using var client = app.GetTestClient();

        var document = JsonNode.Parse(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), CancellationToken.None))!;

        await document["components"]!["schemas"]![nameof(Limits)]!["properties"]![member]![keyword]!.ToString().Should().BeEqualTo(limit);
    }

    [Test]
    public async Task Requires_The_Members_Of_The_Problem_Details()
    {
        await using var app = await Start();
        using var client = app.GetTestClient();

        var document = JsonNode.Parse(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), CancellationToken.None))!;
        var schemas = document["components"]!["schemas"]!;

        await Required(schemas["ProblemDetails"]).Should().BeEquivalentTo(["type", "title"], CollectionOrdering.Matching);
        await Required(schemas["HttpValidationProblemDetails"]).Should().BeEquivalentTo(["type", "title", "errors"], CollectionOrdering.Matching);
        await Required(schemas[nameof(ValidationFailedProblemDetails)]).Should().BeEquivalentTo(["type", "title", "errors"], CollectionOrdering.Matching);
        await Required(schemas[nameof(DeclinedProblemDetails)]).Should().BeEquivalentTo(["type", "title"], CollectionOrdering.Matching);
    }

    private static string?[] Required(JsonNode? schema) => [.. schema!["required"]!.AsArray().Select(x => x!.GetValue<string>()),];

    private static async Task<WebApplication> Start()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOpenApi();
        builder.Services.AddOpenApiTestsValidators();
        new ValidationOpenApiJoint().Register(await Context(), builder.Services);
        var app = builder.Build();
        app.MapOpenApi();
        app.MapPost("/launchers", (Launcher launcher) => TypedResults.Ok(launcher)).ProducesProblem(500).ProducesValidationProblem();
        app.MapPost("/limits", (Limits limits) => TypedResults.Ok(limits));
        app.MapGet("/failure", () => TypedResults.UnprocessableEntity(new ValidationFailedProblemDetails()));
        app.MapGet("/declined", () => TypedResults.UnprocessableEntity(new DeclinedProblemDetails()));
        await app.StartAsync();
        return app;
    }

    // An application's own, whose errors are left out when there are none.
    public sealed class DeclinedProblemDetails : ProblemDetails
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[] Errors { get; set; } = null!;
    }

    [Validate]
    public sealed class Limits
    {
        [Length(3, 8)]
        public string Code { get; set; } = "";

        [Length(2, 4)]
        public List<int> Crews { get; set; } = [];

        [MinLength(1)]
        [MaxLength(5)]
        public List<int> Stages { get; set; } = [];

        [ExclusiveBetween(0, 90)]
        public int Angle { get; set; }

        [GreaterThanOrEqualTo(10)]
        [LessThan(500)]
        public int Payload { get; set; }
    }

    [Validate]
    public interface IHasContact
    {
        [EmailAddress]
        string Contact { get; }
    }

    [Validate]
    public abstract class Vehicle
    {
        [InclusiveBetween(1, 10)]
        public int Stages { get; set; }
    }

    [Validate]
    public sealed partial class Launcher : Vehicle, IHasContact
    {
        [NotEmpty]
        [MinLength(10)]
        [MaxLength(30)]
        public string SerialNumber { get; set; } = "";

        // The repository's global usings make [NotNull] the nullable analysis attribute: the rule is named in full.
        [Rocket.Surgery.LaunchPad.Validation.Rules.NotNull]
        public string? Name { get; set; }

        [GreaterThan(0)]
        public double Thrust { get; set; }

        [LessThanOrEqualTo(100)]
        [GreaterThanOrEqualTo(1, Severity = ValidationSeverity.Warning)]
        public int Crew { get; set; }

        public string Code { get; set; } = "";

        public string Contact { get; set; } = "";

        public string? Homepage { get; set; }

        [NotEmpty]
        public List<string> Tags { get; set; } = [];

        public int Budget { get; set; }

        [LessThanOrEqualTo(Member = nameof(Budget))]
        public int Spent { get; set; }

        public string? Notes { get; set; }

        [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
        private static void Validate(IValidationBuilder<Launcher> v)
        {
            v.Ensure(x => x.Code).Matches("^[A-Z]+$");
            v.Ensure(x => x.Homepage).Url();
            v.Ensure(x => x.Notes).MaxLength(200).When(x => x.Crew > 0);
            v.EnsureEach(x => x.Tags).MaxLength(12);
        }
    }

    private static async Task<IDovetailContext> Context() =>
        await DovetailContext.FromAsync(DovetailContextBuilder.Create([], new Dictionary<object, object>(), []));
}
