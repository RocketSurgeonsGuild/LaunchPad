using System.Collections;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Eventing;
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
using Rocket.Surgery.LaunchPad.Primitives.Analyzers;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Registry;

namespace Generators.Core.Tests;

/// <summary>
///     Every generator of LaunchPad and of Primitives, with three edits: another file, a line above the declaration, and something the generator
///     reads. Only the last one may write a file again, as each written file is parsed and bound again in an editor. A generator that isn't in
///     <see cref="Cases" /> fails <see cref="Should_Cover_Every_Generator" />.
/// </summary>
public class GeneratorCachingTests
{
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER"]);

    private const string Unrelated = "public static class Unrelated { public const int Value = 1; }";

    /// <summary>A generator with a source it writes files for.</summary>
    /// <param name="Generator">The generator.</param>
    /// <param name="Steps">The steps of its pipeline that must not change with the first two edits.</param>
    /// <param name="Source">The declarations it reads.</param>
    /// <param name="From">What the real change replaces in the source, and in the file the generator writes.</param>
    /// <param name="To">What it is replaced with.</param>
    /// <param name="Others">Files that aren't edited.</param>
    public sealed record Case(Type Generator, string[] Steps, string Source, string From, string To, params string[] Others)
    {
        /// <summary>What the file says before the change, where that isn't <see cref="From" /> itself.</summary>
        public string Shows { get; init; } = From;

        /// <inheritdoc />
        public override string ToString() => Generator.Name;
    }

    /// <summary>A source a generator reports a diagnostic for, which has to follow the declaration when it moves.</summary>
    public sealed record Reported(Type Generator, string Id, string Source, params string[] Others)
    {
        /// <summary>The start of the names of the libraries the project doesn't reference.</summary>
        public string? Without { get; init; }

        /// <inheritdoc />
        public override string ToString() => $"{Generator.Name} {Id}";
    }

    // What Foundation's templates declare: several generators write their file only where the joint that calls it is.
    private const string Joints = """
        namespace Rocket.Surgery.LaunchPad.Foundation.Generated
        {
            internal sealed class LaunchPadEventHostsJoint;
            internal sealed class LaunchPadOpenApiDocumentsJoint;
            internal sealed class LaunchPadIdempotentRequestsJoint;
            internal sealed class LaunchPadValidationResultsJoint;
            internal sealed class LaunchPadAuthorizationRefusalsJoint;
            internal sealed class LaunchPadValidatorsJoint;
        }
        """;

    private static string Operations(string host, string request = "GetRocket") => $$"""
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;
        using System.Runtime.Serialization;

        namespace Sample
        {
            [DataContract] public sealed record RocketModel([property: DataMember(Order = 1)] System.Guid Id);

            public static class {{request}}
            {
                [ApiOperation(Summary = "Before the edit")]
                [DataContract] public sealed record Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest<RocketModel>;
            }

            [Operation<{{request}}.Request>]
            {{host}}
        }
        """;

    private static string EventHost(string transport) => $$"""
        #nullable enable
        using Rocket.Surgery.LaunchPad.Events;

        namespace Sample
        {
            [Event(Name = "before.edit")] public partial record CountdownHeld(string Reason);

            public class LaunchContext(Microsoft.EntityFrameworkCore.DbContextOptions<LaunchContext> options) : Microsoft.EntityFrameworkCore.DbContext(options);

            [EventHost(EventTransport.{{transport}})]
            [Sends<CountdownHeld>]
            public static partial class LaunchEvents;
        }
        """;

    // A response that can carry a refusal, a validation failure and a misused idempotency key.
    private const string Requests = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Sample
        {
            public record RocketModel(string Name);
            public union BeforeResult(RocketModel, NotFound, Unauthorized, Forbidden, UnprocessableEntity, Conflict);
            public sealed record CreateRocket(string Name, Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey) : IRequest<BeforeResult>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent;
        }
        """;

    private const string Members = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.HotChocolate;

        namespace Sample
        {
            public partial record Rocket
            {
                public System.Guid Id { get; init; }
                public string? BeforeEdit { get; set; }
                [Rocket.Surgery.LaunchPad.Api.ApiIgnore] public int Stages { get; init; }
            }

            [InheritFrom(typeof(Rocket))] public partial record EditRocket : IRequest<Rocket> { public int Other { get; init; } }
            [InheritFrom<Rocket>] public partial record CopyRocket : IRequest<Rocket> { public int Other { get; init; } }
            public partial record PatchRocket : IPropertyTracking<Rocket>, IRequest<Rocket> { public System.Guid Id { get; init; } }
            public partial record GraphRocket : IOptionalTracking<PatchRocket> { public System.Guid Id { get; init; } }
            [Mutable(typeof(Rocket))] public partial class RocketViewModel;
            [Mutable<Rocket>] public partial class OtherViewModel;
        }
        """;

    private const string Primitives = """
        using Rocket.Surgery.LaunchPad.Primitives;

        namespace Sample
        {
            [StringPrimitive, MaxLength(10)] public sealed partial record BeforeEdit;
            [StrongId<System.Guid>] public sealed partial record OrderId;
        }
        """;

    /// <summary>The generators, each with what it writes a file for.</summary>
    public static readonly Case[] Table =
        [
            new(typeof(MinimalApiGenerator), ["HostNames", "HostModels"], Operations("public static partial class RocketsEndpoints;"), "Before the edit", "After the edit"),
            new(typeof(ControllerGenerator), ["HostNames", "HostModels"], Operations("public partial class RocketsController;"), "Before the edit", "After the edit"),
            new(typeof(GrpcServiceGenerator), ["HostNames", "HostModels"], Operations("public partial class RocketsService;"), "GetRocket", "FindRocket"),
            new(typeof(GraphQLMutationGenerator), ["HostNames", "HostModels"], Operations("public partial class RocketMutations;", "CreateRocket"), "Before the edit", "After the edit"),
            new(
                typeof(GrpcProtoServiceGenerator),
                ["HostNames", "HostModels", "ProtoMappings"],
                // The operations of ProtoFirst are in a file of their own, which no edit touches.
                ProtoFirst.Host("[Operation<GetRocket.Request>]"),
                "[Operation<GetRocket.Request>]",
                "[Operation<GetRocket.Request>]\n[Operation<ListRockets.Request>]",
                Contracts.Source,
                ProtoFirst.RocketsProto,
                ProtoFirst.RocketsMappings
            ) { Shows = "GetRocket" },
            new(typeof(OpenApiDocumentsGenerator), ["OpenApiDocuments"], Operations("[OperationHost(Version = \"3\")] public static partial class RocketsEndpoints;"), "Version = \"3\"", "Version = \"4\"", Joints) { Shows = "v3" },
            new(
                typeof(PatchHandlerGenerator),
                ["PatchHandlerCandidates", "PatchHandlerModels"],
                """
                #nullable enable
                using Keryx;
                using System.Threading;
                using System.Threading.Tasks;
                using Rocket.Surgery.LaunchPad.Foundation;

                namespace Sample
                {
                    public record RocketModel(string Id);
                    public record BeforeEdit(string Id) : IRequest<RocketModel>;

                    public record PatchRocket(string Id) : IRequest<RocketModel>, IPropertyTracking<BeforeEdit>
                    {
                        public BeforeEdit ApplyChanges(BeforeEdit state) => state;
                        public void ResetChanges() { }
                    }

                    internal sealed partial class PatchRocketHandler(ISender sender)
                    {
                        private ValueTask<RocketModel> Handle(PatchRocket request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);
                        private partial ValueTask<BeforeEdit> GetRequest(PatchRocket request, CancellationToken cancellationToken) => ValueTask.FromResult(new BeforeEdit(request.Id));
                    }
                }
                """,
                "BeforeEdit",
                "AfterEdit"
            ),
            new(typeof(AuthorizationRefusalGenerator), ["RefusedResponses", "AuthorizationRefusals"], Requests, "BeforeResult", "AfterResult", Joints),
            new(typeof(IdempotentRequestGenerator), ["IdempotentRequestRegistrations"], Requests, "BeforeResult", "AfterResult", Joints),
            new(typeof(ValidationResultGenerator), ["ValidationResults"], Requests, "BeforeResult", "AfterResult", Joints),
            new(typeof(ServerSentEventsGenerator), ["EventHostNames", "ServerSentEventHosts"], EventHost("ServerSentEvents"), "before.edit", "after.edit"),
            new(typeof(SignalRGenerator), ["EventHostNames", "SignalRHosts"], EventHost("SignalR"), "before.edit", "after.edit"),
            new(typeof(AzureServiceBusGenerator), ["EventHostNames", "AzureServiceBusHosts"], EventHost("AzureServiceBus"), "before.edit", "after.edit"),
            new(typeof(EventGenerator), ["Events"], EventHost("ServerSentEvents"), "before.edit", "after.edit"),
            new(typeof(EventHostsGenerator), ["EventHostRegistrations"], EventHost("ServerSentEvents"), "LaunchEvents", "LandingEvents", Joints),
            new(typeof(InheritFromGenerator), ["InheritFromFiles", "GenericInheritFromFiles"], Members, "BeforeEdit", "AfterEdit"),
            new(typeof(MutableGenerator), ["MutableModels", "MutableGenericModels"], Members, "BeforeEdit", "AfterEdit"),
            new(typeof(PropertyTrackingGenerator), ["PropertyTrackingModels"], Members, "BeforeEdit", "AfterEdit"),
            new(typeof(GraphqlOptionalPropertyTrackingGenerator), ["OptionalTrackingModels"], Members, "BeforeEdit", "AfterEdit"),
            new(
                typeof(JsonContextManifestGenerator),
                ["JsonContextManifest"],
                Requests,
                "RocketModel",
                "ShipModel"
            ),
            new(
                typeof(JsonEnumConverterGenerator),
                ["JsonEnums"],
                """
                using System.Text.Json.Serialization;

                namespace Sample
                {
                    public enum BeforeEdit { Falcon, Starship }

                    [JsonSerializable(typeof(BeforeEdit))]
                    public abstract partial class SampleJsonContext : JsonSerializerContext { protected SampleJsonContext() : base(null) { } }
                }
                """,
                "BeforeEdit",
                "AfterEdit"
            ),
            new(
                typeof(ValidatorGenerator),
                ["ValidatedTypes", "ValidationContributors", "ValidatorFiles"],
                """
                #nullable enable
                using Rocket.Surgery.LaunchPad.Validation;
                using Rocket.Surgery.LaunchPad.Validation.Rules;

                namespace Sample
                {
                    [Validate] public partial record Rocket([property: NotEmpty] string BeforeEdit);

                    public record Pad(string Site);

                    public static partial class PadRules
                    {
                        private static void Validate(IValidationBuilder<Pad> v) => v.Ensure(x => x.Site).NotEmpty();
                    }
                }
                """,
                "BeforeEdit",
                "AfterEdit"
            ),
            new(typeof(DomainPrimitiveGenerator), ["DomainPrimitives"], Primitives, "BeforeEdit", "AfterEdit"),
            new(
                typeof(PrimitiveRegistryGenerator),
                ["PrimitiveRegistryLocalTypes", "PrimitiveRegistry"],
                Primitives,
                "BeforeEdit",
                "AfterEdit",
                "namespace Rocket.Surgery.LaunchPad.Primitives.Generated { internal static partial class LaunchPadPrimitives; }"
            ),
        ];

    // They write the attributes, once and from no input.
    private static readonly Type[] WithoutInput = [typeof(AttributesGenerator), typeof(EventAttributesGenerator)];

    private static string Wrong(string declarations) => $$"""
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.HotChocolate;
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;

        namespace Sample
        {
            public record RocketModel(string Id);
            public record GetRocket(string Id) : IRequest<RocketModel>;
            public record FindRocket(string Id) : IRequest<RocketModel>;
            [Rocket.Surgery.LaunchPad.Events.Event] public partial record CountdownHeld(string Reason);
            public class LaunchContext(Microsoft.EntityFrameworkCore.DbContextOptions<LaunchContext> options) : Microsoft.EntityFrameworkCore.DbContext(options);

            {{declarations}}
        }
        """;

    // The reader of a declaration, and the checks of an output of its own, which look the position up again.
    private static readonly Reported[] Problems =
        [
            new(typeof(MinimalApiGenerator), "LPAD1001", Wrong("[Operation<RocketModel>] public static partial class RocketsEndpoints;")),
            new(typeof(MinimalApiGenerator), "LPAD1030", Wrong("[Operation<GetRocket>] public static partial class RocketsEndpoints;")),
            new(
                typeof(MinimalApiGenerator),
                "LPAD1008",
                Wrong("[Operation<GetRocket>(Route = \"one\")] public static partial class RocketsEndpoints; [OperationHost(Group = \"rockets\")] [Operation<FindRocket>(Route = \"one\", Verb = \"GET\")] public static partial class ShipsEndpoints;")
            ),
            new(typeof(MinimalApiGenerator), "LPAD1023", Wrong("[Creates<GetRocket>] public record Created(string Id); public record AddRocket(string Id) : IRequest<Created>; [Operation<AddRocket>] public static partial class RocketsEndpoints;")),
            new(typeof(MinimalApiGenerator), "LPAD1024", Wrong("[OperationHost(Version = \"2\", VersionInQueryString = true)] [Operation<GetRocket>] public static partial class RocketsEndpoints;")) { Without = "Asp.Versioning" },
            new(typeof(MinimalApiGenerator), "LPAD1054", Wrong("[System.Obsolete, Deprecated(\"2030-01-01\")] public record OldRocket(string Id) : IRequest<RocketModel>; [Operation<OldRocket>(Verb = \"GET\", Route = \"old\")] public static partial class RocketsEndpoints;")) { Without = "Asp.Versioning" },
            new(typeof(ControllerGenerator), "LPAD1001", Wrong("[Operation<RocketModel>] public partial class RocketsController;")),
            new(
                typeof(ControllerGenerator),
                "LPAD1008",
                Wrong("[Operation<GetRocket>(Route = \"one\")] public partial class RocketsController; [OperationHost(Group = \"rockets\")] [Operation<FindRocket>(Route = \"one\", Verb = \"GET\")] public partial class ShipsController;")
            ),
            new(typeof(GrpcServiceGenerator), "LPAD1014", Wrong("[Operation<GetRocket>] public partial class RocketsService;")),
            new(typeof(GraphQLMutationGenerator), "LPAD1001", Wrong("[Operation<RocketModel>] public partial class RocketMutations;")),
            new(typeof(GraphQLMutationGenerator), "LPAD1019", Wrong("[Operation<GetRocket>] public partial class RocketMutations;")),
            new(typeof(GrpcProtoServiceGenerator), "LPAD1040", ProtoFirst.Host("[Operation<GetRocket.Request>(Name = \"FindRocket\")]"), Contracts.Source, ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings),
            new(typeof(GrpcProtoServiceGenerator), "LPAD1041", ProtoFirst.Host("[Operation<GetRocket.Request>]"), Contracts.Source, ProtoFirst.RocketsProto) { Without = "ZeroAlloc.Mapping" },
            new(typeof(GrpcProtoServiceGenerator), "LPAD1043", ProtoFirst.Host("[Operation<GetRocket.Request>]"), Contracts.Source, ProtoFirst.RocketsProto),
            new(
                typeof(PatchHandlerGenerator),
                "LPAD1025",
                Wrong(
                    """
                    public record PatchRocket(string Id) : IRequest<RocketModel>, IPropertyTracking<GetRocket> { public GetRocket ApplyChanges(GetRocket state) => state; public void ResetChanges() { } }
                            internal sealed partial class PatchRocketHandler
                            {
                                private partial System.Threading.Tasks.ValueTask<GetRocket> GetRequest(PatchRocket request, System.Threading.CancellationToken cancellationToken) => default;
                            }
                    """
                )
            ),
            new(typeof(IdempotentRequestGenerator), "LPAD1049", Wrong("public record AddRocket(int Id) : IRequest<RocketModel>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent { Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? Rocket.Surgery.LaunchPad.Foundation.IIdempotent.IdempotencyKey => null; }")),
            new(typeof(ValidatorGenerator), "LPAD1045", Wrong("[Validate] public record AddRocket([property: NotEmpty] string Name) : IRequest<RocketModel>;")),
            new(typeof(ServerSentEventsGenerator), "LPAD1030", Wrong("[EventHost(EventTransport.ServerSentEvents)] [Sends<CountdownHeld>] public static partial class LaunchEvents;")),
            new(typeof(ServerSentEventsGenerator), "LPAD4008", Wrong("[EventHost(EventTransport.ServerSentEvents)] [Sends<CountdownHeld>] public static partial class LaunchEvents; [EventHost(EventTransport.ServerSentEvents, Group = \"launch\")] [Sends<CountdownHeld>] public static partial class PadEvents;")),
            new(typeof(SignalRGenerator), "LPAD4008", Wrong("[EventHost(EventTransport.SignalR)] [Sends<CountdownHeld>] public static partial class LaunchEvents; [EventHost(EventTransport.SignalR, Group = \"launch\")] [Sends<CountdownHeld>] public static partial class PadEvents;")),
            new(typeof(AzureServiceBusGenerator), "LPAD4033", Wrong("[EventHost(EventTransport.AzureServiceBus)] [Sends<CountdownHeld>] public static partial class LaunchEvents; [EventHost(EventTransport.AzureServiceBus)] [Sends<CountdownHeld>] public static partial class PadEvents;")),
            new(typeof(EventHostsGenerator), "LPAD4012", Wrong("[EventHost(EventTransport.ServerSentEvents, Policy = [\"\"])] [Sends<CountdownHeld>] public static partial class LaunchEvents;")),
            new(typeof(InheritFromGenerator), "LPAD0001", Wrong("[InheritFrom(typeof(RocketModel))] public record EditRocket;")),
            new(typeof(MutableGenerator), "LPAD0001", Wrong("[Mutable(typeof(RocketModel))] public class RocketViewModel;")),
            new(typeof(PropertyTrackingGenerator), "LPAD0001", Wrong("public record PatchRocket : IPropertyTracking<RocketModel>;")),
            new(typeof(GraphqlOptionalPropertyTrackingGenerator), "LPAD0001", Wrong("public partial record PatchRocket : IPropertyTracking<RocketModel>; public record GraphRocket : IOptionalTracking<PatchRocket>;")),
            new(typeof(ValidatorGenerator), "LPAD3101", Wrong("[Validate] public record Pad<T>([property: NotEmpty] string Site);")),
            new(typeof(ValidatorGenerator), "LPAD3102", Wrong("public static partial class Rules { private sealed record Pad(string Site); private static void Validate(IValidationBuilder<Pad> v) => v.Ensure(x => x.Site).NotEmpty(); }")),
            new(typeof(ValidatorGenerator), "LPAD3112", Wrong("public partial class Pad { public string? Site { get; set; } private static void Validate(IValidationBuilder<Pad> v) => v.Ensure(x => x.Site).Must((pad, site) => pad.Site == site); } [InheritFrom(typeof(Pad))] public partial class EditPad;")),
            new(typeof(ValidatorGenerator), "LPAD3112", Wrong("public partial class Pad { public string? Site { get; set; } private static void Validate(IValidationBuilder<Pad> v) => v.Ensure(x => x.Site).Must((pad, site) => pad.Site == site); } public partial class Tower { public string? Site { get; set; } private static void Validate(IValidationBuilder<Tower> v) => v.Include<Pad>(); }")),
            new(typeof(DomainPrimitiveGenerator), "LPAD2101", "using Rocket.Surgery.LaunchPad.Primitives;\nnamespace Sample { [StrongId<double>] public readonly partial record struct PadId; }"),
        ];

    public static IEnumerable<Func<Reported>> Reports() => Problems.Select(z => (Func<Reported>)( () => z ));

    public static IEnumerable<Func<Case>> Cases() => Table.Select(z => (Func<Case>)( () => z ));

    [Test]
    public async Task Should_Cover_Every_Generator()
    {
        var generators = new[] { typeof(MinimalApiGenerator).Assembly, typeof(DomainPrimitiveGenerator).Assembly }
                        .SelectMany(z => z.GetTypes())
                        .Where(z => z.GetCustomAttribute<GeneratorAttribute>() is { });

        await generators.Select(z => z.Name).Should().BeEquivalentTo(Table.Select(z => z.Generator).Concat(WithoutInput).Select(z => z.Name));
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Write_Nothing_Again_When_Another_File_Changes(Case test)
    {
        var (driver, compilation) = await Run(test);

        driver = driver.RunGenerators(Edit(compilation, "Unrelated.cs", Unrelated.Replace("1", "2", StringComparison.Ordinal)), TestContext.Current!.Execution.CancellationToken);

        await ShouldHaveWrittenNothing(driver, test);
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Write_Nothing_Again_When_A_Line_Is_Typed_Above_The_Declaration(Case test)
    {
        var (driver, compilation) = await Run(test);

        driver = driver.RunGenerators(Edit(compilation, "Declaration.cs", LineAbove(test.Source)), TestContext.Current!.Execution.CancellationToken);

        await ShouldHaveWrittenNothing(driver, test);
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Write_Again_When_What_The_Generator_Reads_Changes(Case test)
    {
        var (driver, compilation) = await Run(test);
        var before = Text(driver, test);

        driver = driver.RunGenerators(Edit(compilation, "Declaration.cs", test.Source.Replace(test.From, test.To, StringComparison.Ordinal)), TestContext.Current!.Execution.CancellationToken);

        await Written(driver, test).Any(z => z.Reason is IncrementalStepRunReason.New or IncrementalStepRunReason.Modified).Should().BeTrue();
        await Text(driver, test).Should().NotBeEqualTo(before);
    }

    // What a generator keeps from one edit to the next (DeclarationCache) may never make a file differ from what a build writes.
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Write_What_A_Build_Writes_After_Each_Edit(Case test)
    {
        var (driver, compilation) = await Run(test);
        var changed = test.Source.Replace(test.From, test.To, StringComparison.Ordinal);
        (string File, string Source)[] edits =
        [
            ("Unrelated.cs", "public static class Unrelated { public static int Value() => 1; }"),
            ("Unrelated.cs", "public static class Unrelated { public static int Value() => 2; }"),
            ("Declaration.cs", changed),
            ("Unrelated.cs", "public static class Unrelated { public static int Value() => 3; }"),
            ("Declaration.cs", LineAbove(changed)),
            ("Declaration.cs", test.Source),
        ];
        foreach (var (file, source) in edits)
        {
            compilation = Edit(compilation, file, source);
            driver = driver.RunGenerators(compilation, TestContext.Current!.Execution.CancellationToken);
            var (built, _) = Run(test.Generator, compilation);

            await Text(driver, test).Should().BeEqualTo(Text(built, test));
            await Result(driver, test).Diagnostics.Select(z => z.ToString()).Should().BeEquivalentTo(Result(built, test).Diagnostics.Select(z => z.ToString()));
        }
    }

    // The declaration that is read isn't the one that is edited, and the edit is one that says something else about it.
    [Test]
    [Arguments(typeof(JsonContextManifestGenerator), "public record GetRocket(string Id) : Query;", "public abstract record Query : Keryx.IRequest<Before>; public class Before; public class After;", "IRequest<Before>", "IRequest<After>")]
    [Arguments(typeof(ValidatorGenerator), "[Rocket.Surgery.LaunchPad.Validation.Rules.Validate] public partial class Ship { [Rocket.Surgery.LaunchPad.Validation.Rules.NotEmpty] public string Name { get; set; } [Rocket.Surgery.LaunchPad.Validation.Rules.ValidateNested] public Pad Pad { get; set; } }", "[Rocket.Surgery.LaunchPad.Validation.Rules.Validate] public partial class Pad { [Rocket.Surgery.LaunchPad.Validation.Rules.NotEmpty] public string Site { get; set; } }", "[Rocket.Surgery.LaunchPad.Validation.Rules.NotEmpty] ", "")]
    [Arguments(typeof(DomainPrimitiveGenerator), "[Rocket.Surgery.LaunchPad.Primitives.StringPrimitive, Rocket.Surgery.LaunchPad.Primitives.MaxLength(Limits.Max)] public sealed partial record Code;", "public static class Limits { public const int Max = 10; }", "Max = 10", "Max = 20")]
    public async Task Should_Write_Again_When_What_A_Declaration_Names_Changes_In_Another_File(Type generator, string source, string other, string from, string to)
    {
        var (driver, compilation) = Run(generator, source, [other]);
        var before = Files(driver);

        compilation = Edit(compilation, "Other0.cs", other.Replace(from, to, StringComparison.Ordinal));
        driver = driver.RunGenerators(compilation, TestContext.Current!.Execution.CancellationToken);

        await Files(driver).Should().NotBeEqualTo(before);
        await Files(driver).Should().BeEqualTo(Files(Run(generator, compilation).Driver));

        string Files(GeneratorDriver ran) => string.Join("\n", Result(ran, generator).GeneratedSources.Select(z => z.SourceText.ToString()));
    }

    [Test]
    [MethodDataSource(nameof(Reports))]
    public async Task Should_Report_At_The_New_Position_When_A_Line_Is_Typed_Above_The_Declaration(Reported test)
    {
        var (driver, compilation) = Run(test.Generator, test.Source, test.Others, test.Without);
        var before = Diagnostics(driver);
        await before.Should().NotBeEmpty();

        driver = driver.RunGenerators(Edit(compilation, "Declaration.cs", LineAbove(test.Source)), TestContext.Current!.Execution.CancellationToken);

        await Diagnostics(driver).Should().BeEquivalentTo(before.Select(z => z with { Line = z.Line + 1 }));

        (string Message, int Line, int Character)[] Diagnostics(GeneratorDriver ran) =>
            [
                .. Result(ran, test.Generator).Diagnostics.Where(z => z.Id == test.Id)
                                              .Select(z => (Message: z.GetMessage(), Span: z.Location.GetLineSpan()))
                                              .Where(z => z.Span.Path == "Declaration.cs")
                                              .Select(z => (z.Message, z.Span.StartLinePosition.Line, z.Span.StartLinePosition.Character)),
            ];
    }

    // The diagnostic has to be in the syntax tree of the compilation, where the compiler looks for the directive.
    [Test]
    [Arguments("", true)]
    [Arguments("#pragma warning disable LPAD0002\n", false)]
    public async Task Should_Let_A_Pragma_Silence_A_Warning(string directive, bool isReported)
    {
        var (driver, _) = Run(
            typeof(InheritFromGenerator),
            directive + "using Rocket.Surgery.LaunchPad.Foundation;\nnamespace Sample { [InheritFrom(typeof(System.UriBuilder))] public partial class Address; }",
            []
        );

        await Result(driver, typeof(InheritFromGenerator)).Diagnostics.Any(z => z is { Id: "LPAD0002", IsSuppressed: false }).Should().BeEqualTo(isReported);
    }

    // The validators are made together, as one can run another, and written one by one.
    [Test]
    public async Task Should_Leave_The_Other_Validators_Alone_When_One_Type_Changes()
    {
        const string source = """
            using Rocket.Surgery.LaunchPad.Validation.Rules;
            namespace Sample
            {
                [Validate] public partial record Pad([property: NotEmpty] string Site);
                [Validate] public partial record Rocket([property: NotEmpty] string BeforeEdit);
                [Validate] public partial record Tower([property: NotEmpty] string Name);
            }
            """;
        var test = new Case(typeof(ValidatorGenerator), [], source, "BeforeEdit", "AfterEdit");
        var (driver, compilation) = await Run(test);

        driver = driver.RunGenerators(Edit(compilation, "Declaration.cs", source.Replace("BeforeEdit", "AfterEdit", StringComparison.Ordinal)), TestContext.Current!.Execution.CancellationToken);

        await Text(driver, test).Should().Contain("AfterEdit");
        var files = Written(driver, test).Select(z => (Name: TypeOf(z.Value), z.Reason)).ToDictionary(z => z.Name, z => z.Reason);
        await files.Keys.Where(z => z.StartsWith("Sample.", StringComparison.Ordinal)).Should().BeEquivalentTo(["Sample.Pad", "Sample.Rocket", "Sample.Tower"]);
        await files.Where(z => z.Value != IncrementalStepRunReason.Cached).Select(z => z.Key).Should().BeEquivalentTo(["Sample.Rocket"]);

        static string TypeOf(object output)
        {
            var file = ( (IEnumerable)( (System.Runtime.CompilerServices.ITuple)output )[0]! ).Cast<object>().Single();
            var name = (string)file.GetType().GetProperty("HintName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(file)!;
            return name.Split(".Validator.")[0];
        }
    }

    // LPAD1030 needs every type the JSON contexts of the project and its references declare, which takes far longer to find than all else a
    // generator does. A project without a host has nothing to check.
    [Test]
    [Arguments(typeof(MinimalApiGenerator), "[Operation<GetRocket>] public static partial class RocketsEndpoints;")]
    [Arguments(typeof(MinimalApiGenerator), "[Operation<GetRocket>] public static partial class RocketsEndpoints;", "[Operation<GetRocket>] public partial class RocketsController;")]
    [Arguments(typeof(ServerSentEventsGenerator), "[EventHost(EventTransport.ServerSentEvents)] [Sends<CountdownHeld>] public static partial class LaunchEvents;")]
    [Arguments(typeof(SignalRGenerator), "[EventHost(EventTransport.SignalR)] [Sends<CountdownHeld>] public static partial class LaunchEvents;")]
    [Arguments(typeof(AzureServiceBusGenerator), "[EventHost(EventTransport.AzureServiceBus)] [Sends<CountdownHeld>] public static partial class LaunchEvents;")]
    public async Task Should_Look_For_Json_Contexts_Only_Where_There_Is_A_Host(Type generator, string host, string otherHost = "")
    {
        const string context = """
            namespace Sample
            {
                public sealed record Declared;
                [System.Text.Json.Serialization.JsonSerializable(typeof(Declared))]
                public abstract class RocketsJsonContext() : System.Text.Json.Serialization.JsonSerializerContext(null);
            }
            """;
        var (driver, compilation) = Run(generator, Wrong(otherHost), [context]);
        await Found().Should().BeEmpty();

        driver = driver.RunGenerators(Edit(compilation, "Declaration.cs", Wrong(host)), TestContext.Current!.Execution.CancellationToken);
        await Found().Should().Contain("global::Sample.Declared");
        await Result(driver, generator).Diagnostics.Select(z => z.Id).Should().Contain("LPAD1030");

        driver = driver.RunGenerators(compilation, TestContext.Current!.Execution.CancellationToken);
        await Found().Should().BeEmpty();
        await Result(driver, generator).Diagnostics.Should().BeEmpty();

        string[] Found() => [.. Result(driver, generator).TrackedSteps["JsonCoverage"].SelectMany(z => z.Outputs).SelectMany(z => ( (IEnumerable)z.Value.GetType().GetProperty("Types")!.GetValue(z.Value)! ).Cast<string>())];
    }

    // What an output that writes files is given. A model without a position can still have a member for one, which is filled in when a
    // declaration is wrong, so the members are looked at and not only what this source puts in them.
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Write_Files_From_Models_Without_Positions(Case test)
    {
        var (driver, _) = await Run(test);
        var found = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var (value, _) in WrittenFrom(driver, test)) Forbidden(value, value.GetType().Name, found, [with(ReferenceEqualityComparer.Instance)], []);

        await found.Should().BeEmpty();
    }

    private static readonly Type[] ForbiddenTypes =
        [typeof(ISymbol), typeof(SyntaxNode), typeof(SyntaxTree), typeof(SyntaxReference), typeof(Compilation), typeof(SemanticModel), typeof(Location), typeof(Diagnostic), typeof(TextSpan), typeof(LinePositionSpan), typeof(LinePosition), typeof(FileLinePositionSpan)];

    private static void Forbidden(object value, string path, SortedSet<string> found, HashSet<object> seen, HashSet<Type> seenTypes)
    {
        ForbiddenMembers(value.GetType(), path, found, seenTypes);
        if (value is string || value.GetType().IsPrimitive || value.GetType().IsEnum || !seen.Add(value)) return;
        if (value is IEnumerable items)
        {
            foreach (var item in items)
            {
                if (item is { }) Forbidden(item, path + "[]", found, seen, seenTypes);
            }

            return;
        }

        foreach (var field in value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (field.GetValue(value) is { } held) Forbidden(held, path, found, seen, seenTypes);
        }
    }

    private static void ForbiddenMembers(Type type, string path, SortedSet<string> found, HashSet<Type> seen)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying) type = underlying;
        if (type.GetElementType() is { } element) type = element;
        if (ForbiddenTypes.Any(z => z.IsAssignableFrom(type)))
        {
            found.Add($"{path}: {type.Name}");
            return;
        }

        if (!seen.Add(type)) return;
        foreach (var argument in type.GetGenericArguments()) ForbiddenMembers(argument, path, found, seen);
        if (type.Assembly != typeof(MinimalApiGenerator).Assembly && type.Assembly != typeof(DomainPrimitiveGenerator).Assembly) return;
        foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) ForbiddenMembers(field.FieldType, $"{type.Name}.{field.Name}", found, seen);
    }

    private static async Task ShouldHaveWrittenNothing(GeneratorDriver driver, Case test)
    {
        await Written(driver, test).Should().NotBeEmpty();
        await Written(driver, test).Select(z => z.Reason).Should().All(reason => reason == IncrementalStepRunReason.Cached);
        foreach (var step in test.Steps)
        {
            var reasons = Result(driver, test).TrackedSteps[step].SelectMany(z => z.Outputs.Select(o => o.Reason)).ToArray();
            await reasons.Should().NotBeEmpty();
            await reasons.Should().All(reason => reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged);
        }
    }

    private static string LineAbove(string source) => "// A line above.\n" + source;

    private static GeneratorRunResult Result(GeneratorDriver driver, Case test) => Result(driver, test.Generator);

    private static GeneratorRunResult Result(GeneratorDriver driver, Type generator) => driver.GetRunResult().Results.Single(z => z.Generator.GetGeneratorType() == generator);

    private static string Text(GeneratorDriver driver, Case test) =>
        string.Join("\n", Result(driver, test).GeneratedSources.Where(z => !z.HintName.EndsWith("Attribute.cs", StringComparison.Ordinal)).Select(z => z.SourceText.ToString()));

    // The outputs that wrote at least one file; one that only reports diagnostics may run as often as it likes.
    private static (object Value, IncrementalStepRunReason Reason)[] Written(GeneratorDriver driver, Case test) =>
        [.. Outputs(driver, test).SelectMany(z => z.Outputs).Where(z => WritesFiles(z.Value))];

    private static IEnumerable<IncrementalGeneratorRunStep> Outputs(GeneratorDriver driver, Case test) => Result(driver, test).TrackedOutputSteps.SelectMany(z => z.Value);

    private static IEnumerable<(object Value, IncrementalStepRunReason Reason)> WrittenFrom(GeneratorDriver driver, Case test) =>
        Outputs(driver, test).Where(z => z.Outputs.Any(o => WritesFiles(o.Value))).SelectMany(z => z.Inputs).Select(z => z.Source.Outputs[z.OutputIndex]);

    // The value of an output is the files and the diagnostics it added, in types that are Roslyn's own.
    private static bool WritesFiles(object value) =>
        value is System.Runtime.CompilerServices.ITuple { Length: > 0 } output && output[0] is IEnumerable files && files.Cast<object>().Any();

    private static CSharpCompilation Edit(CSharpCompilation compilation, string file, string source) =>
        compilation.ReplaceSyntaxTree(compilation.SyntaxTrees.Single(z => z.FilePath == file), Parse(file, source));

    private static SyntaxTree Parse(string file, string source) => CSharpSyntaxTree.ParseText(source, ParseOptions, file);

    // Everything the test project itself is compiled against, which is every library a generator looks for.
    internal static readonly MetadataReference[] Libraries =
        [.. ReferenceAssemblies.All];

    // Rocket.Surgery.LaunchPad.HotChocolate brings an endpoint extension of the same name as ASP.NET Core's, which the other tests of this
    // project use, so its one interface is declared here, in an assembly of the package's name.
    internal static readonly MetadataReference[] References =
        [
            .. Libraries,
            CSharpCompilation.Create(
                "Rocket.Surgery.LaunchPad.HotChocolate",
                [Parse("Package.cs", "namespace Rocket.Surgery.LaunchPad.HotChocolate { public interface IOptionalTracking<out T> where T : Rocket.Surgery.LaunchPad.Foundation.IPropertyTracking; }")],
                Libraries,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            ).ToMetadataReference(),
        ];

    private static async Task<(GeneratorDriver Driver, CSharpCompilation Compilation)> Run(Case test)
    {
        var (driver, compilation) = Run(test.Generator, test.Source, test.Others);
        // A source the generator makes nothing of would pass every check.
        await Written(driver, test).Should().NotBeEmpty();
        await Result(driver, test).Exception.Should().BeNull();
        await Text(driver, test).Should().Contain(test.Shows);
        return (driver, compilation);
    }

    internal static (GeneratorDriver Driver, CSharpCompilation Compilation) Run(Type generator, string source, string[] others, string? without = null)
    {
        var compilation = CSharpCompilation.Create(
            "Sample",
            [Parse("Declaration.cs", source), Parse("Unrelated.cs", Unrelated), .. others.Select((other, index) => Parse($"Other{index}.cs", other))],
            References.Where(z => without is null || !Path.GetFileName(z.Display ?? "").StartsWith(without, StringComparison.Ordinal)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        return Run(generator, compilation);
    }

    private static (GeneratorDriver Driver, CSharpCompilation Compilation) Run(Type generator, CSharpCompilation compilation)
    {
        // The attributes come from these generators; all others see them, as in a build.
        var generators = new[] { typeof(AttributesGenerator), typeof(EventAttributesGenerator), typeof(DomainPrimitiveGenerator), generator }
                        .Distinct()
                        .Select(z => ( (IIncrementalGenerator)Activator.CreateInstance(z)! ).AsSourceGenerator());
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators,
            parseOptions: ParseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true)
        );
        return (driver.RunGenerators(compilation), compilation);
    }
}
