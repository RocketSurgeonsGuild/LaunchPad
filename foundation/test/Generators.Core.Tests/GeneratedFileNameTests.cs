using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers;
using Rocket.Surgery.LaunchPad.Analyzers.Api;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Controllers;
using Rocket.Surgery.LaunchPad.Analyzers.Api.GraphQL;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Grpc;
using Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Patch;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Events;
using Rocket.Surgery.LaunchPad.Analyzers.Idempotency;
using Rocket.Surgery.LaunchPad.Analyzers.Json;
using Rocket.Surgery.LaunchPad.Analyzers.Validation;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Registry;
using Rocket.Surgery.LaunchPad.TestSupport;

namespace Generators.Core.Tests;

/// <summary>
///     Every generator of LaunchPad and of Primitives with names C# allows and a file's name can't have as they are. Roslyn refuses a file name
///     that is used twice, whatever its case, or that has the <c>@</c> of a keyword; the generator then writes nothing at all (CS8785). A
///     generator that isn't in <see cref="Cases" /> fails <see cref="Should_Cover_Every_Generator" />.
/// </summary>
public class GeneratedFileNameTests
{
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER"]);

    /// <summary>Where a type is declared.</summary>
    public sealed record Place(string File, string Namespace, string? Container, string Name)
    {
        public string FullName => string.Join('.', new[] { Namespace, Container, Name }.Where(z => !string.IsNullOrEmpty(z)));
    }

    // Each has a file of its own, some of the same name in different folders.
    private static readonly Place[] Places =
        [
            new("One/Request.cs", "Sample.One", null, "Request"),
            new("Two/Request.cs", "Sample.Two", null, "Request"),
            new("Sku.cs", "Sample", null, "Sku"),
            new("Codes/SKU.cs", "Sample", null, "SKU"),
            new("Stock/Order.cs", "Sample.Stock", null, "Order"),
            new("STOCK/Order.cs", "Sample.STOCK", null, "Order"),
            new("Event/Launch.cs", "Sample.@event", null, "Launch"),
            new("Class/Launch.cs", "Sample", "@class", "Launch"),
            new("Struct.cs", "Sample", null, "@struct"),
            // names a type can have only with the @, though they are no reserved words
            new("Record.cs", "Sample", null, "@record"),
            new("File.cs", "Sample", "@required", "@file"),
            new("Extension.cs", "Sample", "@closed", "@extension"),
            new("Union.cs", "Sample", "@partial", "@union"),
            new("Scoped.cs", "Sample", null, "@scoped"),
            new("A_B.cs", "Sample", null, "A_B"),
            new("A.cs", "Sample", "A", "B"),
            new("B_C.cs", "Sample", "A", "B_C"),
            new("C.cs", "Sample", "A_B_", "C"),
            new("Launch.cs", "", null, "Launch"),
        ];

    /// <summary>A generator with what it writes a file for, under any name.</summary>
    /// <param name="Generator">The generator.</param>
    /// <param name="Declare">Declares it, from its name and a number no other one of the project has.</param>
    public sealed record Case(Type Generator, Func<string, int, string> Declare)
    {
        /// <summary>How many files it writes for one of them.</summary>
        public int FilesForEach { get; init; } = 1;

        /// <summary>How many it writes for them all, where it has none for each.</summary>
        public int FilesForAll { get; init; }

        /// <summary>Whether what it writes a file for can't be in another type.</summary>
        public bool IsTopLevel { get; init; }

        /// <summary>What else the project declares, from the full names of the declarations.</summary>
        public Func<IEnumerable<string>, string> Shared { get; init; } = static _ => "";

        /// <summary>What a name ends with, for a type the generator knows by that.</summary>
        public string Suffix { get; init; } = "";

        /// <summary>Files the declarations need.</summary>
        public string[] Others { get; init; } = [];

        /// <summary>What the compiler reports.</summary>
        public string[] Expected { get; init; } = [];

        public Place[] Places => [.. GeneratedFileNameTests.Places.Where(z => !IsTopLevel || z.Container is null).Select(z => z with { Name = z.Name + Suffix })];

        /// <inheritdoc />
        public override string ToString() => Generator.Name;
    }

    private const string Declarations = """
        #nullable enable
        global using Keryx;
        global using Rocket.Surgery.LaunchPad.Api;
        global using Rocket.Surgery.LaunchPad.Events;
        global using Rocket.Surgery.LaunchPad.Foundation;
        global using Rocket.Surgery.LaunchPad.HotChocolate;
        global using Rocket.Surgery.LaunchPad.Validation;
        global using Rocket.Surgery.LaunchPad.Validation.Rules;
        global using Contracts;
        global using System.Runtime.Serialization;
        global using System.Text.Json.Serialization;
        global using System.Threading;
        global using System.Threading.Tasks;

        namespace Contracts
        {
            [DataContract] public sealed record Model([property: DataMember(Order = 1)] string Id);
            [DataContract] public sealed record GetModel([property: DataMember(Order = 1)] string Id) : IRequest<Model>;
            [Event(Name = "held")] public sealed record Held(string Reason);
            public record Ship { public string? Name { get; init; } }
            public class ShipState { public string? Name { get; set; } }
            public partial record PatchShip : IPropertyTracking<Ship>, IRequest<Ship>;

            [JsonSerializable(typeof(Model)), JsonSerializable(typeof(GetModel)), JsonSerializable(typeof(Held)), JsonSerializable(typeof(Ship))]
            public abstract partial class ContractsJsonContext : JsonSerializerContext { protected ContractsJsonContext() : base(null) { } }
        }
        """;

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

    private static string Host(string type, int index) => $"[OperationHost(Group = \"g{index}\")] [Operation<GetModel>] public {type};";

    private static string EventHost(string transport, string name, int index) =>
        $"[EventHost(EventTransport.{transport}, Group = \"g{index}\")] [Sends<Held>] public static partial class {name};";

    private static string Response(string name, int index) =>
        $"public union {name}(Model, NotFound, Unauthorized, Forbidden, UnprocessableEntity, Conflict); public sealed record Ask{index}([property: NotEmpty] string Name, [property: IdempotencyKey] string? Key) : IRequest<{name}>;";

    private static readonly Case[] Table =
        [
            new(typeof(MinimalApiGenerator), static (name, index) => Host($"static partial class {name}", index)) { IsTopLevel = true, Suffix = "Api" },
            new(typeof(ControllerGenerator), static (name, index) => Host($"partial class {name} : Microsoft.AspNetCore.Mvc.ControllerBase", index)) { IsTopLevel = true },
            new(typeof(GrpcServiceGenerator), static (name, _) => $"[Operation<GetModel>] public partial class {name};") { IsTopLevel = true, Suffix = "Service" },
            new(typeof(GrpcProtoServiceGenerator), static (name, _) => $"[Operation<Sample.Contracts.Rockets.GetRocket.Request>] public partial class {name} : Sample.Protos.Rockets.RocketsBase;")
            {
                IsTopLevel = true, Others = [Contracts.For(Mediator.Keryx), ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings],
            },
            new(typeof(GraphQLMutationGenerator), static (name, index) => $"[HotChocolate.Types.ExtendObjectType(\"Mutation\")] [Operation<GetModel>(Verb = \"POST\", Name = \"Get{index}\")] public partial class {name};") { IsTopLevel = true },
            new(typeof(OpenApiDocumentsGenerator), static (name, index) => Host($"static partial class {name}", index)) { IsTopLevel = true, Suffix = "Api", FilesForAll = 1, Shared = static _ => Joints },
            new(typeof(ServerSentEventsGenerator), static (name, index) => EventHost("ServerSentEvents", name, index)) { IsTopLevel = true },
            new(typeof(SignalRGenerator), static (name, index) => EventHost("SignalR", name, index)) { IsTopLevel = true },
            new(typeof(AzureServiceBusGenerator), static (name, index) => $"[EventHost(EventTransport.AzureServiceBus)] [Sends<Contracts.Held{index}>] public static partial class {name};")
            {
                IsTopLevel = true,
                // Each host has an event of its own: one event goes to one topic.
                Others =
                    [
                        $"namespace Contracts {{ {string.Concat(Enumerable.Range(0, Places.Length).Select(z => $"[JsonSerializable(typeof(Held{z}))]"))} public abstract partial class EventsJsonContext : JsonSerializerContext {{ protected EventsJsonContext() : base(null) {{ }} }} }}",
                        .. Enumerable.Range(0, Places.Length).Select(z => $"namespace Contracts {{ [Event(Name = \"held{z}\")] public sealed record Held{z}(string Reason); }}"),
                    ],
                Shared = static _ => "namespace Contracts { public class LaunchContext(Microsoft.EntityFrameworkCore.DbContextOptions<LaunchContext> options) : Microsoft.EntityFrameworkCore.DbContext(options); }",
            },
            new(typeof(EventHostsGenerator), static (name, index) => EventHost("ServerSentEvents", name, index)) { IsTopLevel = true, FilesForAll = 1, Shared = static _ => Joints },
            new(typeof(AuthorizationRefusalGenerator), Response) { FilesForAll = 1, Shared = static _ => Joints },
            new(typeof(IdempotentRequestGenerator), Response) { FilesForAll = 1, Shared = static _ => Joints },
            new(typeof(ValidationResultGenerator), Response) { FilesForAll = 1, Shared = static _ => Joints },
            new(typeof(JsonContextManifestGenerator), static (name, _) => $"public sealed record {name}(string Name) : IRequest<Model>;") { FilesForAll = 1 },
            new(typeof(InheritFromGenerator), static (name, index) => $"[InheritFrom(typeof(Ship))] [InheritFrom<From{index}>] public partial record {name}; public partial record From{index} {{ public string? Code {{ get; init; }} }}") { FilesForEach = 2 },
            new(typeof(MutableGenerator), static (name, _) => $"[Mutable<Ship>] public partial class {name};"),
            new(typeof(PropertyTrackingGenerator), static (name, _) => $"public partial record {name} : IPropertyTracking<Ship>;"),
            new(typeof(GraphqlOptionalPropertyTrackingGenerator), static (name, _) => $"public partial record {name} : IOptionalTracking<PatchShip>;"),
            new(typeof(DomainPrimitiveGenerator), static (name, _) => $"[Rocket.Surgery.LaunchPad.Primitives.StringPrimitive] public sealed partial record {name};"),
            new(typeof(PrimitiveRegistryGenerator), static (name, _) => $"[Rocket.Surgery.LaunchPad.Primitives.StringPrimitive] public sealed partial record {name};")
            {
                FilesForAll = 2, Shared = static _ => "namespace Rocket.Surgery.LaunchPad.Primitives.Generated { internal static partial class LaunchPadPrimitives; }",
            },
            new(typeof(JsonEnumConverterGenerator), static (name, _) => $"public enum {name} {{ Falcon, Starship }}")
            {
                FilesForAll = 1,
                Shared = static names => $"namespace Contracts {{ {string.Concat(names.Select(z => $"[JsonSerializable(typeof({z}))]"))} public abstract partial class EnumsJsonContext : JsonSerializerContext {{ protected EnumsJsonContext() : base(null) {{ }} }} }}",
            },
            // The validator of the type and the rule methods of its function.
            new(typeof(ValidatorGenerator), static (name, index) => $"public partial record {name}(string Name); public static partial class Rules{index} {{ private static void Validate(IValidationBuilder<{name}> v) => v.Ensure(x => x.Name).NotEmpty(); }}") { FilesForEach = 2 },
            new(
                typeof(PatchHandlerGenerator),
                static (name, index) => $$"""
                    public record PatchModel{{index}}(string Id) : IRequest<Model>, IPropertyTracking<GetModel>
                    {
                        public GetModel ApplyChanges(GetModel state) => state;
                        public void ResetChanges() { }
                    }

                    internal sealed partial class {{name}}(ISender sender)
                    {
                        private ValueTask<Model> Handle(PatchModel{{index}} request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);
                        private partial ValueTask<GetModel> GetRequest(PatchModel{{index}} @event, CancellationToken @out) => ValueTask.FromResult(new GetModel(@event.Id));
                    }
                    """
            ),
        ];

    // They write the attributes, once and from no input.
    private static readonly Type[] WithoutInput = [typeof(AttributesGenerator), typeof(EventAttributesGenerator)];

    public static IEnumerable<Func<Case>> Cases() => Table.Select(z => (Func<Case>)( () => z ));

    [Test]
    public async Task Should_Cover_Every_Generator() =>
        await Generators.Select(z => z.Name).Should().BeEquivalentTo(Table.Select(z => z.Generator).Concat(WithoutInput).Select(z => z.Name));

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Write_Every_File(Case test, CancellationToken cancellationToken)
    {
        var compilation = Compile(test, test.Places);
        // All generators run, as in a build: what one writes calls what another one does.
        var driver = Driver(Generators).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, cancellationToken);
        var result = Result(driver, test);

        await result.Exception.Should().BeNull();
        await string.Join('\n', result.Diagnostics).Should().BeEqualTo("");
        await Names(result, test).Count.Should().BeEqualTo(test.FilesForAll > 0 ? test.FilesForAll : test.FilesForEach * test.Places.Length);
        await Names(result, test).Where(z => !z.EndsWith(".g.cs", StringComparison.Ordinal)).Should().BeEmpty();
        CompilerDiagnostics.AssertCompiles(compilation, output, test.Expected, cancellationToken);
    }

    // A name that followed from what else there is would change with a type that has nothing to do with it.
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Name_A_File_By_Its_Type_Alone(Case test, CancellationToken cancellationToken)
    {
        var all = Written(test.Places);
        await Written([.. test.Places.Reverse()]).Should().BeEquivalentTo(all);
        foreach (var place in test.Places) await Written([place]).Except(all).Should().BeEmpty();

        IReadOnlyList<string> Written(Place[] places) => Names(Result(Driver([.. WithoutInput, typeof(DomainPrimitiveGenerator), test.Generator]).RunGenerators(Compile(test, places), cancellationToken), test), test);
    }

    // The parts of one type: each writes a file, whatever the names of their own files are.
    [Test]
    [Arguments("One/Edit.cs", "Two/Edit.cs")]
    [Arguments("Edit.cs", "Edit.Names.cs")]
    public async Task Should_Write_A_File_For_Each_Part_That_Inherits(string first, string second, CancellationToken cancellationToken)
    {
        var compilation = Compile(
            [
                Parse("Contracts.cs", Declarations),
                Parse("Codes.cs", "namespace Sample { public partial record Codes { public string? Code { get; init; } } }"),
                Parse(first, "namespace Sample { [InheritFrom(typeof(Ship))] public partial record Edit; }"),
                Parse(second, "namespace Sample { [InheritFrom(typeof(Codes))] public partial record Edit; }"),
            ]
        );
        var driver = Driver(Generators).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, cancellationToken);

        await driver.GetRunResult().Results.Single(z => z.Generator.GetGeneratorType() == typeof(InheritFromGenerator)).GeneratedSources.Length.Should().BeEqualTo(2);
        CompilerDiagnostics.AssertCompiles(compilation, output, [], cancellationToken);
    }

    // One type or container for which a generator writes several files, or files beside those of another one.
    [Test]
    [Arguments("[InheritFrom(typeof(Ship)), InheritFrom<Codes>] public partial record Edit : IRequest<Ship>;")]
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<One.Rocket> v) => v.Ensure(x => x.Name).NotEmpty(); private static void Validate(IValidationBuilder<Two.Rocket> v) => v.Ensure(x => x.Name).NotEmpty(); }")]
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<One.Rocket> v) => v.Ensure(x => x.Name).NotEmpty(); private static void Validate(IValidationBuilder<One.Rocket> v, System.TimeProvider clock) => v.Ensure(x => x.Name).NotEmpty(); private static void Validate(IValidationBuilder<Rocket2> v) => v.Ensure(x => x.Name).NotEmpty(); }")]
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<Sku> v) => v.Ensure(x => x.Name).NotEmpty(); private static void Validate(IValidationBuilder<SKU> v) => v.Ensure(x => x.Name).NotEmpty(); }")]
    // A member of Order, the member of a type in it, and each of the two types as a whole.
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<Order> v) { v.Ensure(x => x.Line_Name).NotEmpty(); v.Ensure(x => x.Line).NotEmpty(); v.Ensure(x => x).Must(z => z.Line is { }); } private static void Validate(IValidationBuilder<Order.Lines> v) => v.Ensure(x => x).Must(z => z.Name is { }); private static void Validate(IValidationBuilder<Order.Line_> v) { v.Ensure(x => x.Name).NotEmpty(); v.Ensure(x => x).Must(z => z.Name is { }); } }")]
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<Keywords> v, System.TimeProvider @event) => v.Ensure(x => x.@class).NotEmpty().Must(@is => @is.Length < @event.GetUtcNow().Year); }")]
    // A field and a parameter of the validator are named after the class.
    [Arguments("public partial class Event(System.TimeProvider clock) : IValidatorDefinition<Keywords> { public void Validate(IValidationBuilder<Keywords> v) => v.Ensure(x => x.@class).Must(z => z.Length < clock.GetUtcNow().Year); }")]
    [Arguments("[Rocket.Surgery.LaunchPad.Primitives.StringPrimitive] public sealed partial record Code; [Rocket.Surgery.LaunchPad.Primitives.ValueObject] public readonly partial record struct Keyword { public int @int { get; init; } public string @class { get; init; } public string? @event { get; init; } public Code @is { get; init; } public Code? @out { get; init; } }")]
    public async Task Should_Write_Files_Beside_Each_Other(string declaration, CancellationToken cancellationToken)
    {
        var compilation = Compile(
            [
                Parse("Contracts.cs", Declarations),
                Parse(
                    "Types.cs",
                    "namespace Sample.One { public record Rocket(string Name); } namespace Sample.Two { public record Rocket(string Name); } namespace Sample { public record Rocket2(string Name); public record Order(string Line_Name, string Line) { public record Lines(string Name); public record Line_(string Name); } public record Keywords(string @class); public record Sku(string Name); public record SKU(string Name); public partial record Codes { public string? Code { get; init; } } }"
                ),
                Parse("Declaration.cs", $"namespace Sample {{ {declaration} }}"),
            ]
        );
        var driver = Driver(Generators).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, cancellationToken);

        await driver.GetRunResult().Results.Where(z => z.Exception is { }).Select(z => z.Exception!.Message).Should().BeEmpty();
        CompilerDiagnostics.AssertCompiles(compilation, output, [], cancellationToken);
    }

    // A function's file is named after the type it validates, and not after how many others there are.
    [Test]
    public async Task Should_Name_The_File_Of_A_Function_By_What_It_Validates(CancellationToken cancellationToken)
    {
        const string types = "namespace Sample.One { public record Rocket(string Name); } namespace Sample.Two { public record Rocket(string Name); }";
        string[] functions = [.. sourceArray.Select(z => $"namespace Sample {{ public static partial class Rules {{ private static void Validate(IValidationBuilder<{z}.Rocket> v) => v.Ensure(x => x.Name).NotEmpty(); }} }}")];

        var both = Files(functions);
        await Files([functions[1], functions[0]]).Should().BeEquivalentTo(both);
        await Files([functions[1]]).Except(both).Should().BeEmpty();

        string[] Files(string[] declarations) =>
            [
                .. Driver([typeof(ValidatorGenerator)])
                  .RunGenerators(Compile([Parse("Contracts.cs", Declarations), Parse("Types.cs", types), .. declarations.Select((z, index) => Parse($"{index}.cs", z))]), cancellationToken)
                  .GetRunResult()
                  .GeneratedTrees.Select(z => Path.GetFileName(z.FilePath))
                  .Where(static z => z.StartsWith("Sample.Rules.", StringComparison.Ordinal)),
            ];
    }

    // The validator of a type in another assembly is found by its name: without it, the rules of that type would be left out.
    [Test]
    [MethodDataSource(nameof(PlaceNames))]
    public async Task Should_Run_The_Rules_Of_Another_Assembly(Place place, CancellationToken cancellationToken)
    {
        var declaration = $"[Validate] public partial record {place.Name}([property: NotEmpty] string Name);";
        if (place.Container is { } container) declaration = $"public static partial class {container} {{ {declaration} }}";
        var library = Compile([Parse("Usings.cs", RuleUsings), Parse("Library.cs", place.Namespace.Length == 0 ? declaration : $"namespace {place.Namespace} {{ {declaration} }}")])
           .WithAssemblyName("Library");
        var x = Driver([typeof(ValidatorGenerator)]).RunGeneratorsAndUpdateCompilation(library, out var built, out _, cancellationToken);
        using var assembly = new MemoryStream();
        await built.Emit(assembly, cancellationToken: cancellationToken).Success.Should().BeTrue();

        var application = CSharpCompilation.Create(
            "Application",
            [Parse("Usings.cs", RuleUsings), Parse("Derived.cs", $"namespace App {{ [Validate] public record Derived(string Name) : global::{place.FullName}(Name); }}")],
            [.. GeneratorCachingTests.References, MetadataReference.CreateFromImage(assembly.ToArray())],
            library.Options
        );
        var validator = Driver([typeof(ValidatorGenerator)]).RunGeneratorsAndUpdateCompilation(application, out var output, out _, cancellationToken).GetRunResult().GeneratedTrees.Single(static z => z.FilePath.Contains("App.Derived.", StringComparison.Ordinal));

        await validator.ToString().Should().Contain("GeneratedValidator.ValidateDeclared(");
        CompilerDiagnostics.AssertCompiles(application, output, [], cancellationToken);
    }

    private const string RuleUsings = "global using Rocket.Surgery.LaunchPad.Validation.Rules;";

    public static IEnumerable<Func<Place>> PlaceNames() => Places.Select(z => (Func<Place>)( () => z ));

    // Both attributes write the same members, which can't compile. The compiler says so where the members are, and not that nothing was written.
    [Test]
    [Arguments("[Mutable(typeof(Ship))] [Mutable<Ship>] public partial class Edit;", "")]
    [Arguments("[Mutable(typeof(Ship))] public partial class Edit;", "[Mutable(typeof(Model))] public partial class Edit;")]
    [Arguments("[Mutable<Ship>] public partial class Edit;", "[Mutable<Ship>] public partial class Edit;")]
    public async Task Should_Write_A_File_For_Each_Of_Two_Mutable_Attributes(string first, string second, CancellationToken cancellationToken)
    {
        var compilation = Compile([Parse("Contracts.cs", Declarations), Parse("One.cs", $"namespace Sample {{ {first} }}"), Parse("Two.cs", $"namespace Sample {{ {second} }}")]);
        var result = Driver(Generators).RunGenerators(compilation, cancellationToken).GetRunResult().Results.Single(z => z.Generator.GetGeneratorType() == typeof(MutableGenerator));

        await result.Exception.Should().BeNull();
        await result.GeneratedSources.Length.Should().BeEqualTo(2);
    }

    // The names themselves: they are the same in every build, and an ordinary type's validator is named after it.
    [Test]
    public async Task Should_Keep_The_Names(CancellationToken cancellationToken)
    {
        var compilation = Compile(
            [
                Parse("Contracts.cs", Declarations),
                Parse("Declaration.cs", "namespace Sample { [Validate] public record Rocket([property: NotEmpty] string Name); [Validate] public record A_B([property: NotEmpty] string Name); public static class A { [Validate] public record B([property: NotEmpty] string Name); } }"),
            ]
        );
        var result = Driver([typeof(ValidatorGenerator)]).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, cancellationToken).GetRunResult();

        await result.GeneratedTrees.Select(z => Path.GetFileName(z.FilePath)).Where(z => z.StartsWith("Sample.", StringComparison.Ordinal)).Should().BeEquivalentTo(["Sample.Rocket.Validator.8cda7e30.g.cs", "Sample.A_B.Validator.19e8ede0.g.cs", "Sample.A.B.Validator.50081701.g.cs"]);
        await output.GetTypeByMetadataName("Sample.RocketGeneratedValidator").Should().NotBeNull();
        await output.GetTypeByMetadataName("Sample.A_0BGeneratedValidator").Should().NotBeNull();
        await output.GetTypeByMetadataName("Sample.A_BGeneratedValidator").Should().NotBeNull();
    }

    // A file's name has 255 characters at most, and an application can have the generated files written to disk.
    [Test]
    public async Task Should_Keep_The_End_Of_A_Long_Name(CancellationToken cancellationToken)
    {
        var name = string.Join(".", Enumerable.Repeat("Exploration", 30));
        var compilation = Compile([Parse("Contracts.cs", Declarations), Parse("Declaration.cs", $"namespace {name} {{ [Validate] public record Rocket([property: NotEmpty] string Name); }}")]);
        var result = Driver([typeof(ValidatorGenerator)]).RunGenerators(compilation, cancellationToken).GetRunResult();

        var file = Path.GetFileName(result.GeneratedTrees.Single(z => z.FilePath.Contains("Rocket.Validator.", StringComparison.Ordinal)).FilePath);
        await file.Length.Should().BeLessThan(120);
    }

    private static readonly Type[] Generators =
        [
            .. new[] { typeof(MinimalApiGenerator).Assembly, typeof(DomainPrimitiveGenerator).Assembly }
              .SelectMany(z => z.GetTypes())
              .Where(z => z.GetCustomAttribute<GeneratorAttribute>() is { }),
        ];

    // What it writes for the declarations; its files with a fixed name are the same in every project.
    private static List<string> Names(GeneratorRunResult result, Case test) =>
        [.. result.GeneratedSources.Select(z => z.HintName).Where(z => test.FilesForAll > 0 ? z is not ( "PrimitiveAttributes.g.cs" or RoslynAttribute ) : !IsFixed(z))];

    private static bool IsFixed(string name) =>
        name.StartsWith("Rocket.Surgery.LaunchPad.", StringComparison.Ordinal) || name.StartsWith("LaunchPad", StringComparison.Ordinal) || name.StartsWith("Contracts.", StringComparison.Ordinal) || name is "PrimitiveAttributes.g.cs" or RoslynAttribute;

    // Roslyn's own, which AddEmbeddedAttributeDefinition writes.
    private const string RoslynAttribute = "Microsoft.CodeAnalysis.EmbeddedAttribute.cs";
    private static readonly string[] sourceArray = new[] { "One", "Two" };

    private static GeneratorRunResult Result(GeneratorDriver driver, Case test) => driver.GetRunResult().Results.Single(z => z.Generator.GetGeneratorType() == test.Generator);

    private static GeneratorDriver Driver(IEnumerable<Type> generators) =>
        CSharpGeneratorDriver.Create(generators.Distinct().Select(z => ( (IIncrementalGenerator)Activator.CreateInstance(z)! ).AsSourceGenerator()), parseOptions: ParseOptions);

    private static CSharpCompilation Compile(Case test, Place[] places) =>
        Compile(
            [
                Parse("Contracts.cs", Declarations),
                Parse("Shared.cs", test.Shared(places.Select(z => "global::" + z.FullName))),
                .. test.Others.Select((other, index) => Parse($"Other{index}.cs", other)),
                .. places.Select(place => Parse(place.File, Declare(test, place))),
            ]
        );

    private static string Declare(Case test, Place place)
    {
        var declaration = test.Declare(place.Name, Array.FindIndex(Places, z => z.File == place.File));
        if (place.Container is { } container) declaration = $"public partial class {container}\n{{\n{declaration}\n}}";
        return "#nullable enable\n" + ( place.Namespace.Length == 0 ? declaration : $"namespace {place.Namespace}\n{{\n{declaration}\n}}" );
    }

    private static CSharpCompilation Compile(IEnumerable<SyntaxTree> trees) =>
        CSharpCompilation.Create("Sample", trees, GeneratorCachingTests.References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    private static SyntaxTree Parse(string file, string source) => CSharpSyntaxTree.ParseText(source, ParseOptions, file);
}
