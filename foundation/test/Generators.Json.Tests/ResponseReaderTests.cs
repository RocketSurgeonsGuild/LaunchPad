using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts;
using Rocket.Surgery.LaunchPad.Analyzers.Json;

namespace Generators.Json.Tests;

/// <summary>
///     The JSON context manifest of a library, the check for missing JSON metadata (LPAD1030) and the generated servers read the same requests,
///     unions and pages. Where they didn't, a type would be missing from the application's JSON context and the endpoint would fail when it runs.
/// </summary>
public partial class ResponseReaderTests() : GeneratorTest()
{
    protected override bool ReportsJsonMetadata => true;

    private static readonly System.Reflection.Assembly Foundation = typeof(Rocket.Surgery.LaunchPad.Foundation.NotFound).Assembly;

    /// <summary>A request interface, the types it needs, and what the three have to read in it.</summary>
    /// <param name="Name">What the case is about.</param>
    /// <param name="Answers">The request interface.</param>
    /// <param name="Declarations">The response type, where it is one of the case's own.</param>
    /// <param name="Json">The type the server writes as JSON, or null when it writes none.</param>
    /// <param name="Listed">The types of the response the manifest lists.</param>
    /// <param name="Errors">The error cases a server answers in its own shape.</param>
    public sealed record Case(string Name, string Answers, string Declarations, string? Json, string[] Listed, params string[] Errors)
    {
        public override string ToString() => Name;
    }

    public static IEnumerable<Func<Case>> Cases()
    {
        yield return () => new("a plain response", "IRequest<RocketModel>", "", "RocketModel", ["RocketModel"]);
        yield return () => new("no response", "IRequest", "", null, []);
        yield return () => new("no content", "IRequest<NoContent>", "", null, []);
        yield return () => new("a stream", "IStreamRequest<RocketModel>", "", "RocketModel", ["RocketModel", "global::System.Collections.Generic.IAsyncEnumerable<RocketModel>"]);
        yield return () => new("a union", "IRequest<Result>", "public union Result(RocketModel, NotFound, NameConflict);", "RocketModel", ["RocketModel", "NameConflict"], "NotFound", "NameConflict");
        yield return () => new("a union that may be null", "IRequest<Result?>", "public union Result(RocketModel, NotFound);", "RocketModel", ["RocketModel"], "NotFound");
        yield return () => new("a stream of unions", "IStreamRequest<Result>", "public union Result(RocketModel, NameConflict);", "RocketModel", ["RocketModel", "NameConflict"], "NameConflict");
        yield return () => new("a union with no content", "IRequest<Result>", "public union Result(NoContent, NotFound);", null, [], "NotFound");
        yield return () => new("a union of error cases only", "IRequest<Result>", "public union Result(NameConflict, NotFound);", "NameConflict", ["NameConflict"], "NotFound");
        // Only NoContent itself is no answer: one that may be null is a value, and so is each item of a stream.
        yield return () => new("a union with no content or null", "IRequest<Result>", "public union Result(NoContent?, NotFound);", "NoContent", ["NoContent"], "NotFound");
        yield return () => new("a stream of no content", "IStreamRequest<NoContent>", "", "NoContent", ["NoContent", "global::System.Collections.Generic.IAsyncEnumerable<NoContent>"]);
        yield return () => new("a stream of unions with no content", "IStreamRequest<Result>", "public union Result(NoContent, NotFound);", "NoContent", ["NoContent"], "NotFound");
        // The value of the union, though it has what a problem has: no name or attribute says that it is an error.
        yield return () => new(
            "a union whose value has problem data", "IRequest<Result>",
            "public sealed record OutOfFuel(string? Detail, string? Title, string? Link, string? Instance) : IProblemDetailsData { public System.Collections.Generic.IDictionary<string, object?> Properties { get; } = new System.Collections.Generic.Dictionary<string, object?>(); } public union Result(OutOfFuel, NotFound);",
            "OutOfFuel", ["OutOfFuel"], "NotFound"
        );
        // One case is no choice: every reader takes the type as a plain response, which is written as it is.
        yield return () => new("a union of one case", "IRequest<Result>", "public union Result(RocketModel);", "Result", ["Result"]);
        yield return () => new("a union of one error case", "IRequest<Result>", "public union Result(NameConflict);", "Result", ["Result"]);
        yield return () => new("a class with the attribute", "IRequest<Result>", Union("[System.Runtime.CompilerServices.Union] public sealed class Result", "public object? Value { get; }"), "RocketModel", ["RocketModel", "NameConflict"], "NameConflict");
        yield return () => new(
            "a struct with the interface only", "IRequest<Result>",
            Union("public readonly struct Result : System.Runtime.CompilerServices.IUnion", "private readonly object? _value; object? System.Runtime.CompilerServices.IUnion.Value => _value;", "_value"),
            "RocketModel", ["RocketModel", "NameConflict"], "NameConflict"
        );
        // Neither a constructor nobody else can call nor one with a ref parameter makes a case.
        yield return () => new(
            "a class with one case and other constructors", "IRequest<Result>",
            "[System.Runtime.CompilerServices.Union] public sealed class Result { public Result(RocketModel value) => Value = value; internal Result(NameConflict value) => Value = value; public Result(ref NotFound value) => Value = value; public object? Value { get; } }",
            "Result", ["Result"]
        );
        yield return () => new("a page by cursor", "IRequest<CursorPage<RocketModel>>", "", "global::Rocket.Surgery.LaunchPad.Foundation.CursorPage<RocketModel>", ["global::Rocket.Surgery.LaunchPad.Foundation.CursorPage<RocketModel>", "RocketModel"]);
        yield return () => new("a page by number", "IRequest<OffsetPage<RocketModel>>", "", "global::Rocket.Surgery.LaunchPad.Foundation.OffsetPage<RocketModel>", ["global::Rocket.Surgery.LaunchPad.Foundation.OffsetPage<RocketModel>", "RocketModel"]);
        yield return () => new(
            "a union with a page", "IRequest<Result>", "public union Result(CursorPage<RocketModel>, NameConflict);",
            "global::Rocket.Surgery.LaunchPad.Foundation.CursorPage<RocketModel>", ["global::Rocket.Surgery.LaunchPad.Foundation.CursorPage<RocketModel>", "RocketModel", "NameConflict"], "NameConflict"
        );
    }

    private static string Union(string declaration, string value, string field = "Value") =>
        $"{declaration} {{ public Result(RocketModel value) => {field} = value; public Result(NameConflict value) => {field} = value; {value} }}";

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Read_A_Response_Alike(Case @case)
    {
        var (contracts, listed) = await Library(@case);
        string[] expected = [.. @case.Listed.Append("Ask.Request").Select(Named).Order(StringComparer.Ordinal)];

        await string.Join('\n', listed).Should().BeEqualTo(string.Join('\n', expected));

        // With all of the manifest declared nothing is missing; with none of it, what the server reads and writes is, and all of that is in the manifest.
        string[] written = @case.Json is { } json ? [Named("Ask.Request"), Named(json)] : [Named("Ask.Request")];
        await ( await Missing(contracts, listed) ).Should().BeEmpty();
        await string.Join('\n', await Missing(contracts, [])).Should().BeEqualTo(string.Join('\n', written.Order(StringComparer.Ordinal)));
    }

    // A stream of unions included, which has another way to write an error case.
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Answer_The_Same_Error_Cases_On_Every_Transport(Case @case)
    {
        var (contracts, _) = await Library(@case);
        foreach (var (transport, builder, host) in new[]
        {
            ("Minimal API", Server(contracts), "public static partial class RocketsEndpoints;"),
            ("controller", Controllers(contracts), "[Microsoft.AspNetCore.Mvc.ApiController] public partial class RocketsController;"),
            ("gRPC", GrpcServer(contracts), "public partial class RocketsService;"),
            ("GraphQL", GraphQLServer(contracts), "public partial class RocketsMutations;"),
        })
        {
            // GraphQL has no stream.
            if (transport == "GraphQL" && @case.Answers.StartsWith("IStreamRequest", StringComparison.Ordinal)) continue;
            var result = await builder.AddReferences(Foundation).AddGlobalOption("build_property.LaunchPadApiRequireJsonContext", "false").AddSources(Host(host)).Build().GenerateAsync(TestContext.CancellationToken);
            var written = string.Join('\n', result.Results.Values.SelectMany(r => r.SyntaxTrees).Where(tree => !tree.FilePath.Contains("Rocket.Surgery.LaunchPad.Api.Generated", StringComparison.Ordinal)));

            string[] all = ["NotFound", "NameConflict"];
            string[] answered = [.. all.Where(name => Regex.IsMatch(written, $@"\bis {Regex.Escape(Named(name))} __error"))];
            await $"{transport}: {string.Join(", ", answered)}".Should().BeEqualTo($"{transport}: {string.Join(", ", all.Where(@case.Errors.Contains))}");
        }
    }

    // System.Text.Json writes metadata for the cases of a union it is given, however many it has.
    [Test]
    [Arguments("public union Result(RocketModel);")]
    [Arguments("public union Result(RocketModel, NameConflict);")]
    public async Task Should_Reach_The_Cases_Of_A_Declared_Union(string union)
    {
        var (contracts, _) = await Library(new("a declared union", "IRequest<RocketModel>", union, "RocketModel", ["RocketModel"]));

        await ( await Missing(contracts, [Named("Ask.Request"), Named("Result")]) ).Should().BeEmpty();
    }

    private async Task<(MetadataReference Reference, string[] Listed)> Library(Case @case)
    {
        var project = TestProjectBuilder
                     .Create("Contracts")
                     .WithLanguageVersion(LanguageVersion.Preview)
                     .WithGenerator<AttributesGenerator>()
                     .WithGenerator<JsonContextManifestGenerator>()
                     .AddReferences([.. ReferenceAssemblies.AspNetCore])
                     .AddReferences(MediatorAssemblies)
                     .AddReferences(Foundation)
                     .AddSources(
                          $$"""
                          #nullable enable
                          using Keryx;
                          using Rocket.Surgery.LaunchPad.Foundation;

                          namespace Sample;

                          public sealed record RocketModel(string Name);
                          public sealed record NameConflict(string Name);
                          {{@case.Declarations}}
                          public static class Ask { public sealed record Request(string Name) : {{@case.Answers}}; }
                          """
                      )
                     .Build();
        var result = await project.GenerateAsync(TestContext.CancellationToken);
        var manifest = result.Results[typeof(JsonContextManifestGenerator)].SyntaxTrees.Single().ToString();
        return (await project.EmitAsync(TestContext.CancellationToken), [.. ListedType().Matches(manifest).Select(match => match.Groups[1].Value).Order(StringComparer.Ordinal)]);
    }

    // The types LPAD1030 names in a server whose JSON context declares the given ones.
    private async Task<string[]> Missing(MetadataReference contracts, IEnumerable<string> declared)
    {
        var result = await Server(contracts)
                          .AddReferences(Foundation)
                          .AddSources(
                               Host("public static partial class RocketsEndpoints;"),
                               $$"""
                               {{string.Join('\n', declared.Select(type => $"[System.Text.Json.Serialization.JsonSerializable(typeof({type}))]"))}}
                               public abstract partial class RocketsJsonContext : System.Text.Json.Serialization.JsonSerializerContext
                               {
                                   protected RocketsJsonContext() : base(null) { }
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);
        return
        [
            .. result.Results.Values.SelectMany(r => r.Diagnostics)
                     .Where(diagnostic => diagnostic.Id == "LPAD1030")
                     .Select(diagnostic => diagnostic.Properties["type"]!)
                     .Order(StringComparer.Ordinal),
        ];
    }

    private static string Host(string declaration) =>
        $"""
        using Rocket.Surgery.LaunchPad.Api;

        [Operation<Sample.Ask.Request>]
        {declaration}
        """;

    // A type of the library by its short name, as the generators write it.
    private static string Named(string type) =>
        type.StartsWith("global::", StringComparison.Ordinal) ? type.Replace("<RocketModel>", "<global::Sample.RocketModel>", StringComparison.Ordinal).Replace("<NoContent>", "<global::Rocket.Surgery.LaunchPad.Foundation.NoContent>", StringComparison.Ordinal)
        : type is "NotFound" or "NoContent" ? "global::Rocket.Surgery.LaunchPad.Foundation." + type
        : "global::Sample." + type;

    [GeneratedRegex(@"typeof\((.+)\)\)\]")]
    private static partial Regex ListedType();
}
