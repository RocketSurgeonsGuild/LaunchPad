using System.Collections.Immutable;
using System.Globalization;
using Builds.TestSupport;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Eventing;
using Rocket.Surgery.LaunchPad.Analyzers.Features;
using Rocket.Surgery.LaunchPad.Analyzers.Grpc;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Controllers;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.MinimalApi;
using Rocket.Surgery.LaunchPad.Analyzers.HotChocolate;
using Rocket.Surgery.LaunchPad.Analyzers.Json;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Analyzers.Members;
using Rocket.Surgery.LaunchPad.Analyzers.OpenApi;
using Rocket.Surgery.LaunchPad.Analyzers.Validation;
using Rocket.Surgery.LaunchPad.Generation;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Registry;
using Case = Generators.Core.Tests.GeneratorCachingTests.Case;

namespace Generators.Core.Tests;

/// <summary>
///     The switches of LaunchPad's features (<c>LaunchPadEnable{Feature}=false</c>): a generator of a feature that is off writes nothing for what the
///     project declares, and LPAD7001 says what is declared for it.
/// </summary>
public class FeatureTests
{
    // Each feature that turns a generator off by itself.
    private static readonly Dictionary<Type, Feature[]> SwitchesOf = new()
    {
        [typeof(MinimalApiGenerator)] = [Feature.AspNetCore],
        [typeof(ControllerGenerator)] = [Feature.AspNetCore, Feature.AspNetCoreMvc],
        [typeof(GrpcServiceGenerator)] = [Feature.Grpc],
        [typeof(GrpcProtoServiceGenerator)] = [Feature.Grpc],
        [typeof(GraphQLMutationGenerator)] = [Feature.HotChocolate],
        [typeof(OpenApiDocumentsGenerator)] = [Feature.OpenApi, Feature.AspNetCore],
        [typeof(PatchHandlerGenerator)] = [Feature.Members],
        [typeof(AuthorizationRefusalGenerator)] = [Feature.Authorization],
        [typeof(IdempotentRequestGenerator)] = [Feature.Idempotency],
        [typeof(ValidationResultGenerator)] = [Feature.Validation],
        [typeof(ValidatorGenerator)] = [Feature.Validation],
        [typeof(ServerSentEventsGenerator)] = [Feature.Events],
        [typeof(SignalRGenerator)] = [Feature.Events],
        [typeof(AzureServiceBusGenerator)] = [Feature.Events, Feature.EventsAzureServiceBus],
        [typeof(EventGenerator)] = [Feature.Events],
        [typeof(EventHostsGenerator)] = [Feature.Events],
        [typeof(InheritFromGenerator)] = [Feature.Members],
        [typeof(MutableGenerator)] = [Feature.Members],
        [typeof(PropertyTrackingGenerator)] = [Feature.Members],
        [typeof(GraphqlOptionalPropertyTrackingGenerator)] = [Feature.Members, Feature.HotChocolate],
        [typeof(JsonContextManifestGenerator)] = [Feature.JsonContexts],
        [typeof(JsonEnumConverterGenerator)] = [Feature.JsonContexts],
        [typeof(DomainPrimitiveGenerator)] = [Feature.Primitives],
        [typeof(PrimitiveRegistryGenerator)] = [Feature.Primitives],
    };

    private const string Usings = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Authorization;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.HotChocolate;
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;

        namespace Sample;

        public record Rocket(string Id);
        public union Result(Rocket, Unauthorized, Forbidden, UnprocessableEntity, Conflict);
        public sealed record GetRocket(string Id) : IRequest<Rocket>;

        """;

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    public static IEnumerable<Func<Case>> Cases() => GeneratorCachingTests.Table.Select(static z => (Func<Case>)( () => z ));

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Write_Nothing_For_A_Feature_That_Is_Off(Case test)
    {
        await SwitchesOf.Keys.Should().Contain(test.Generator);
        await Written(Feature.None).Should().Contain(test.Shows);

        foreach (var feature in SwitchesOf[test.Generator]) await Written(feature).Should().NotContain(test.Shows);

        // And for no other, so that one switch never takes what it isn't about.
        foreach (var feature in Enum.GetValues<Feature>().Except([Feature.None, .. SwitchesOf[test.Generator]])) await Written(feature).Should().Contain(test.Shows);

        string Written(Feature off)
        {
            var (driver, _) = Generate(Project([test.Source, .. test.Others], off), test.Generator);
            return FeatureTests.Written(driver, test.Generator);
        }
    }

    // The build says so where the project doesn't reference what the feature is for. That is no mistake, so nothing is reported for it.
    [Test]
    [Arguments(typeof(MinimalApiGenerator), Feature.AspNetCore)]
    [Arguments(typeof(ControllerGenerator), Feature.AspNetCoreMvc)]
    [Arguments(typeof(GrpcServiceGenerator), Feature.Grpc)]
    [Arguments(typeof(GraphQLMutationGenerator), Feature.HotChocolate)]
    [Arguments(typeof(GraphqlOptionalPropertyTrackingGenerator), Feature.HotChocolate)]
    [Arguments(typeof(AuthorizationRefusalGenerator), Feature.Authorization)]
    [Arguments(typeof(IdempotentRequestGenerator), Feature.Idempotency)]
    internal async Task Should_Write_And_Report_Nothing_Where_The_Library_Of_A_Feature_Is_Not_Referenced(Type generator, Feature feature)
    {
        var test = GeneratorCachingTests.Table.Single(z => z.Generator == generator);
        var project = Project([test.Source, .. test.Others], Feature.None, without: feature);

        var (driver, _) = Generate(project, generator);
        await Written(driver, generator).Should().NotContain(test.Shows);
        await ( await Analyze(project) ).Should().BeEmpty();
    }

    // The joints' templates call these wherever they are written, whether or not the generator found anything.
    [Test]
    [Arguments(typeof(AuthorizationRefusalGenerator), "LaunchPadAuthorizationRefusalsJoint", "AddLaunchPadAuthorizationRefusals")]
    [Arguments(typeof(IdempotentRequestGenerator), "LaunchPadIdempotentRequestsJoint", "AddLaunchPadIdempotentRequests")]
    [Arguments(typeof(OpenApiDocumentsGenerator), "LaunchPadOpenApiDocumentsJoint", "AddLaunchPadOpenApiDocuments")]
    [Arguments(typeof(EventHostsGenerator), "LaunchPadEventHostsJoint", "AddLaunchPadEventHosts")]
    public async Task Should_Still_Write_What_A_Joint_Calls(Type generator, string joint, string method)
    {
        foreach (var feature in SwitchesOf[generator])
        {
            var (_, compilation) = Generate(Project([$"namespace Rocket.Surgery.LaunchPad.Foundation.Generated {{ internal sealed class {joint}; }}"], feature), generator);
            await compilation.GetSymbolsWithName(method).Should().NotBeEmpty();
        }
    }

    [Test]
    [Arguments("AspNetCore", "[Operation<GetRocket>] public static partial class RocketsEndpoints;", "RocketsEndpoints uses ASP.NET Core")]
    [Arguments("AspNetCore", "[Operation<GetRocket>] public partial class RocketsController;", "RocketsController uses ASP.NET Core")]
    [Arguments("AspNetCoreMvc", "[Operation<GetRocket>] public partial class RocketsController;", "RocketsController uses ASP.NET Core MVC")]
    [Arguments("AspNetCore, AspNetCoreMvc", "[Operation<GetRocket>] public partial class RocketsController;", "RocketsController uses ASP.NET Core")]
    [Arguments("AspNetCoreMvc", "[Operation<GetRocket>] public static partial class RocketsEndpoints;", null)]
    [Arguments("Grpc", "[Operation<GetRocket>] public partial class RocketsService;", "RocketsService uses gRPC")]
    [Arguments("HotChocolate", "[Operation<GetRocket>] public partial class RocketMutations;", "RocketMutations uses HotChocolate")]
    [Arguments("HotChocolate", "[Operation<GetRocket>] public partial class RocketQueries;", "RocketQueries uses HotChocolate")]
    [Arguments("AspNetCore, AspNetCoreMvc, Grpc, HotChocolate", "[Operation<GetRocket>] public partial class Rockets;", null)]
    [Arguments("HotChocolate", "public partial record PatchRocket : IPropertyTracking<Rocket>; public partial record GraphRocket : IOptionalTracking<PatchRocket>;", "GraphRocket uses HotChocolate")]
    [Arguments("Validation", "[Validate] public partial record Pad([property: NotEmpty] string Site);", "Pad uses validation")]
    [Arguments("Validation", "public static partial class Rules { private static void Validate(IValidationBuilder<Rocket> v) => v.Ensure(x => x.Id).NotEmpty(); }", "Rules uses validation")]
    [Arguments("Validation", "public record Pad([property: System.ComponentModel.DataAnnotations.Required] string Site) { public void Validate(string text) { } }", null)]
    [Arguments("Authorization", "[RequireSignedIn] public sealed record Launch : IRequest<Result>;", "Launch uses access rules")]
    [Arguments("Authorization", "[AllowAnonymousRequest] public sealed record Launch : IRequest<Result>;", "Launch uses access rules")]
    [Arguments("Events", "[Event] public partial record Launched(string Id);", "Launched uses events")]
    [Arguments("Events", "[EventHost(EventTransport.AzureServiceBus)] public static partial class LaunchEvents;", "LaunchEvents uses events")]
    [Arguments("EventsAzureServiceBus", "[EventHost(EventTransport.AzureServiceBus)] public static partial class LaunchEvents;", "LaunchEvents uses events over Azure Service Bus")]
    [Arguments("EventsAzureServiceBus", "[EventHost(EventTransport.SignalR)] public static partial class LaunchEvents;", null)]
    [Arguments("Idempotency", "public sealed record Launch(global::Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey) : IRequest<Result>, IIdempotent;", "Launch uses idempotency keys")]
    [Arguments("Members", "[InheritFrom(typeof(Rocket))] public partial record EditRocket;", "EditRocket uses copied and tracked members")]
    [Arguments("Members", "[Mutable<Rocket>] public partial class RocketViewModel;", "RocketViewModel uses copied and tracked members")]
    [Arguments("Members", "public partial record PatchRocket : IPropertyTracking<Rocket>;", "PatchRocket uses copied and tracked members")]
    [Arguments("JsonContexts", "[IncludeInJsonContext] public record Pad(string Site);", "Pad uses JSON context manifests")]
    [Arguments("OpenApi", "[Operation<GetRocket>] public static partial class RocketsEndpoints;", null)]
    public async Task Should_Report_What_Uses_A_Feature_That_Is_Off(string features, string source, string? reported)
    {
        var off = Enum.Parse<Feature>(features);
        var diagnostics = await Analyze(Project([Usings + source], off));

        string[] expected = reported is null ? [] : [reported];
        await diagnostics.Select(static z => z.GetMessage(CultureInfo.InvariantCulture).Split(", and ")[0]).Should().BeEquivalentTo(expected);
        foreach (var diagnostic in diagnostics)
        {
            await diagnostic.Severity.Should().BeEqualTo(DiagnosticSeverity.Error);
            await diagnostic.Location.SourceTree!.GetText(Cancellation).ToString(diagnostic.Location.SourceSpan).Should().BeEqualTo(reported!.Split(' ')[0]);
        }

        await ( await Analyze(Project([Usings + source], Feature.None)) ).Should().BeEmpty();
    }

    // The compiler reports these, as it says what an attribute can be on.
    [Test]
    [Arguments(typeof(InheritFromGenerator), "[InheritFrom(typeof(Rocket))] public partial interface IEditRocket;")]
    [Arguments(typeof(InheritFromGenerator), "[InheritFrom<Rocket>] public partial interface IEditRocket;")]
    [Arguments(typeof(MutableGenerator), "[Mutable(typeof(Rocket))] public partial struct RocketViewModel;")]
    [Arguments(typeof(MutableGenerator), "[Mutable<Rocket>] public partial struct RocketViewModel;")]
    [Arguments(typeof(EventGenerator), "[Event] public enum Launched { Now }")]
    [Arguments(typeof(ServerSentEventsGenerator), "[EventHost(EventTransport.ServerSentEvents)] public partial struct LaunchEvents;")]
    [Arguments(typeof(JsonEnumConverterGenerator), "public enum Stage { First } [System.Text.Json.Serialization.JsonSerializable(typeof(Stage))] public partial struct SampleJsonContext;")]
    public async Task Should_Write_Nothing_For_An_Attribute_On_Another_Kind_Of_Type(Type generator, string source)
    {
        var (driver, compilation) = Generate(Project([Usings + source], Feature.None), generator);

        await Written(driver, generator).Should().BeEmpty();
        await compilation.GetDiagnostics(Cancellation).Select(static z => z.Id).Should().Contain("CS0592");
    }

    [Test]
    public async Task Should_Report_No_Rules_Where_Validation_Is_Off()
    {
        const string source = Usings + "[Validate] public partial record Crew([property: NotEmpty] string Name); [Validate] public partial record Pad([property: NotEmpty] string Site, Crew Crew); public record Tower([property: NotEmpty] string Name);";

        await ( await Rules(Feature.None) ).Should().BeEquivalentTo(["LPAD3001", "LPAD3002"]);
        await ( await Rules(Feature.Validation) ).Should().BeEmpty();

        static async Task<string[]> Rules(Feature off) =>
        [
            .. ( await Generate(Project([source], off)).Compilation.WithAnalyzers([new NestedValidationAnalyzer(), new ValidateAnalyzer()]).GetAnalyzerDiagnosticsAsync(Cancellation) ).Select(static z => z.Id),
        ];
    }

    [Test]
    public async Task Should_Name_The_Switch()
    {
        var diagnostics = await Analyze(Project([Usings + "[Validate] public partial record Pad([property: NotEmpty] string Site);"], Feature.Validation));

        await diagnostics.Single().GetMessage(CultureInfo.InvariantCulture).Should().BeEqualTo(
            "Pad uses validation, and LaunchPadEnableValidation is false in this project, so LaunchPad generates nothing for it; remove the setting, or what uses the feature"
        );
    }

    // What an application's libraries were compiled with is theirs. What is missing is what the application adds for them.
    [Test]
    [Arguments("Validation", "[Validate] public sealed partial record Launch([property: NotEmpty] string Id) : IRequest<Result>;", "Library uses validation (Sample.Launch)")]
    [Arguments("Validation", "[Validate] public sealed partial record Settings([property: NotEmpty] string Id);", null)]
    [Arguments("Idempotency", "public sealed record Launch(global::Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey) : IRequest<Result>, IIdempotent;", "Library uses idempotency keys (Sample.Launch)")]
    [Arguments("AspNetCoreMvc", "[Operation<GetRocket>] public partial class AController; [Operation<GetRocket>] public partial class BController; [Operation<GetRocket>] public partial class CController; [Operation<GetRocket>] public partial class DController;", "Library uses ASP.NET Core MVC (Sample.AController, Sample.BController, Sample.CController and others)")]
    [Arguments("Events", "[EventHost(EventTransport.ServerSentEvents)] public static partial class LaunchEvents;", "Library uses events (Sample.LaunchEvents)")]
    [Arguments("Members", "[InheritFrom(typeof(Rocket))] public partial record EditRocket;", null)]
    public async Task Should_Report_A_Library_That_Needs_A_Feature_Its_Application_Turned_Off(string features, string source, string? reported)
    {
        var off = Enum.Parse<Feature>(features);
        var (_, compiled) = Generate(Project([Usings + source], Feature.None, name: "Library"), typeof(ValidatorGenerator));
        using var file = new MemoryStream();
        var emitted = compiled.Emit(file, cancellationToken: Cancellation);
        // The parts of the other generators aren't there, which no source here needs.
        await emitted.Diagnostics.Where(static z => z.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var library = MetadataReference.CreateFromImage(ImmutableArray.Create(file.ToArray()));

        const string program = "return;";
        var application = await Analyze(Project([program], off, OutputKind.ConsoleApplication).AddReferences(library));
        string[] expected = reported is null ? [] : [reported];
        await application.Select(static z => z.GetMessage(CultureInfo.InvariantCulture).Split(", and LaunchPadEnable")[0]).Should().BeEquivalentTo(expected);
        await application.Should().All(static z => z.Location == Location.None);

        // Another library isn't where it has to be on, and an application that turned nothing off has it.
        await ( await Analyze(Project(["public class A;"], off).AddReferences(library)) ).Should().BeEmpty();
        await ( await Analyze(Project([program], Feature.None, OutputKind.ConsoleApplication).AddReferences(library)) ).Should().BeEmpty();
    }

    // The build sets the symbols, and a name that is wrong there does nothing and says nothing.
    [Test]
    public async Task Should_Have_A_Symbol_In_The_Targets_For_Every_Feature()
    {
        var targets = string.Concat(
            Targets("Foundation/build/Rocket.Surgery.LaunchPad.Features.targets"),
            Targets("Primitives/build/Rocket.Surgery.LaunchPad.Primitives.targets")
        );
        foreach (var feature in Enum.GetValues<Feature>().Except([Feature.None]))
        {
            await targets.Should().Contain($"'$({Features.PropertyOf(feature)})' == 'false'");
            await targets.Should().Contain($";{Features.SymbolOf(feature)}</DefineConstants>");
        }

        // And those that follow a reference. The others need nothing but LaunchPad.
        foreach (var feature in new[] { Feature.AspNetCore, Feature.AspNetCoreMvc, Feature.Grpc, Feature.HotChocolate, Feature.OpenApi, Feature.Authorization, Feature.Idempotency })
        {
            await targets.Should().Contain($"Feature=\"{feature.ToString().ToUpperInvariant()}\"");
            await Features.WithoutSymbolOf(feature).Should().BeEqualTo($"LAUNCHPAD_WITHOUT_{feature.ToString().ToUpperInvariant()}");
        }

        await targets.Should().Contain("->'LAUNCHPAD_WITHOUT_%(Identity)')");

        static string Targets(string file) => File.ReadAllText(Path.Combine(Repository.Root, "foundation", "src", file));
    }

    private static string Written(GeneratorDriver driver, Type generator) =>
        string.Join("\n", driver.GetRunResult().Results.Where(z => z.Generator.GetGeneratorType() == generator).SelectMany(static z => z.GeneratedSources).Select(static z => z.SourceText.ToString()));

    private static CSharpCompilation Project(string[] sources, Feature off, OutputKind kind = OutputKind.DynamicallyLinkedLibrary, string name = "Sample", Feature without = Feature.None)
    {
        var symbols = Enum.GetValues<Feature>().Where(z => z != Feature.None && off.HasFlag(z)).Select(Features.SymbolOf)
                          .Concat(Enum.GetValues<Feature>().Where(z => z != Feature.None && without.HasFlag(z)).Select(Features.WithoutSymbolOf));
        var options = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER", .. symbols]);
        return CSharpCompilation.Create(name, sources.Select((z, i) => CSharpSyntaxTree.ParseText(z, options, $"Source{i}.cs")), GeneratorCachingTests.References, new(kind, nullableContextOptions: NullableContextOptions.Enable));
    }

    private static (GeneratorDriver Driver, Compilation Compilation) Generate(CSharpCompilation compilation, params Type[] generators)
    {
        var all = new[] { typeof(AttributesGenerator), typeof(EventAttributesGenerator) }
                 .Concat(generators)
                 .Concat(generators.Contains(typeof(PrimitiveRegistryGenerator)) ? [typeof(DomainPrimitiveGenerator)] : []);
        var driver = CSharpGeneratorDriver.Create(all.Select(static z => ( (IIncrementalGenerator)Activator.CreateInstance(z)! ).AsSourceGenerator()), parseOptions: (CSharpParseOptions)compilation.SyntaxTrees[0].Options)
                                          .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out _, Cancellation);
        return (driver, updated);
    }

    private static async Task<ImmutableArray<Diagnostic>> Analyze(CSharpCompilation compilation) =>
        await Generate(compilation).Compilation.WithAnalyzers([new FeatureAnalyzer()]).GetAnalyzerDiagnosticsAsync(Cancellation);
}
