using HotChocolate;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Members;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.HotChocolate;

namespace Analyzers.Tests;

/// <summary>What the generators of <c>IPropertyTracking</c>, <c>IOptionalTracking</c> and <c>[Mutable]</c> write compiles for the types an application has.</summary>
public class TrackingCompileTests() : GeneratorTest()
{
    /// <summary>A request, the type that tracks its changes, and the GraphQL input that makes one of those.</summary>
    /// <param name="Name">What the case is about.</param>
    /// <param name="Model">What the project, or the assembly it references, has in the namespace <c>Sample.Contracts</c>.</param>
    /// <param name="Requests">What the project has in the namespace <c>Sample.Requests</c>.</param>
    /// <param name="Tracked">The members that are tracked, with their types: <c>int Count</c>.</param>
    public sealed record Case(string Name, string Model, string Requests, params string[] Tracked)
    {
        public override string ToString() => Name;
    }

    private const string RecordStruct = "a record struct";
    private const string Both = "public partial record Patch : IPropertyTracking<Model>; public partial record Input : IOptionalTracking<Patch>;";
    private const string BothClasses = "public partial class Patch : IPropertyTracking<Model>; public partial class Input : IOptionalTracking<Patch>;";

    // The types a member can have that the generated file can't name by their simple name.
    private const string Types = "namespace Sample.Parts { public class Part; public struct Size; public enum Shape { Round, Square } public class Box<T> { public class Lid; } } namespace Sample.Others { public class Part; }";

    private static readonly Case[] _cases =
    [
        new("an array of a type in another namespace", "public record Model { public Sample.Parts.Part[] Parts { get; init; } = []; }", Both, "global::Sample.Parts.Part[] Parts"),
        new("arrays that can be null", "public class Model { public Sample.Parts.Part?[]? Parts { get; set; } public Sample.Parts.Size[,][] Sizes { get; set; } = null!; }", BothClasses, "global::Sample.Parts.Part?[]? Parts", "global::Sample.Parts.Size[,][] Sizes"),
        new(
            "nested generic arguments",
            "public record Model { public System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Sample.Parts.Part?>>? Parts { get; init; } public Sample.Parts.Box<Sample.Parts.Size>.Lid Lid { get; init; } = new(); }",
            Both,
            "global::System.Collections.Generic.Dictionary<string, global::System.Collections.Generic.List<global::Sample.Parts.Part?>>? Parts",
            "global::Sample.Parts.Box<global::Sample.Parts.Size>.Lid Lid"
        ),
        new("two types with one name", "public record Model { public Sample.Parts.Part? First { get; init; } public Sample.Others.Part? Second { get; init; } }", Both, "global::Sample.Parts.Part? First", "global::Sample.Others.Part? Second"),
        new("tuples", "public record Model { public (int Count, Sample.Parts.Part? Part) Pair { get; init; } }", Both, "(int Count, global::Sample.Parts.Part? Part) Pair"),
        new("keywords", "public record Model { public string @event { get; init; } = \"\"; public int @class { get; init; } }", Both, "string @event", "int @class"),
        new("keywords of a class", "public class Model { public string @event { get; set; } = \"\"; public int? @class { get; set; } }", BothClasses, "string @event", "int? @class"),
        new("a type that is a keyword", "public record @struct { public int Count { get; init; } }", "public partial record @class : IPropertyTracking<@struct>; public partial record @record : IOptionalTracking<@class>;", "int Count"),
        new(
            "parameters that are keywords",
            "public record Model { public int Count { get; init; } }",
            "public partial record Patch(string @event) : IPropertyTracking<Model> { public int Class { get; init; } } public partial record Input : IOptionalTracking<Patch> { public string @event { get; set; } = \"\"; }",
            "int Count"
        ),
        new("a member named like a parameter or a variable", "public record Model { public int state { get; init; } public int value { get; init; } }", Both, "int state", "int value"),
        new("a member of a class named like a parameter or a variable", "public class Model { public int state { get; set; } public int value { get; set; } }", BothClasses, "int state", "int value"),
        new("a member of its own named like a parameter", "public record Model { public int Count { get; init; } }", "public partial record Patch : IPropertyTracking<Model> { public int Value { get; init; } } public partial record Input : IOptionalTracking<Patch>;", "int Count"),
        new(
            "values and enums that can't be null",
            "public record Model { public int Count { get; init; } public Sample.Parts.Size Size { get; init; } public Sample.Parts.Shape Shape { get; init; } }",
            Both,
            "int Count",
            "global::Sample.Parts.Size Size",
            "global::Sample.Parts.Shape Shape"
        ),
        new(
            "values and enums that can be null",
            "public class Model { public int? Count { get; set; } public Sample.Parts.Size? Size { get; set; } public Sample.Parts.Shape? Shape { get; set; } }",
            BothClasses,
            "int? Count",
            "global::Sample.Parts.Size? Size",
            "global::Sample.Parts.Shape? Shape"
        ),
        new("in a generic type", "public record Model { public int Count { get; init; } }", "public partial class Outer<T> where T : class { " + Both + " }", "int Count"),
        new("in a struct", "public record Model { public int Count { get; init; } }", "public partial struct Outer { " + Both + " }", "int Count"),
        new("in a record struct", "public record Model { public int Count { get; init; } }", "public readonly partial record struct Outer { " + Both + " }", "int Count"),
        new("in an interface", "public record Model { public int Count { get; init; } }", "public partial interface IOuter<T> { " + Both + " }", "int Count"),
        new(
            "a generic type",
            "public record Model<T> { public T? Item { get; init; } public System.Collections.Generic.List<T> Items { get; init; } = []; public int Count { get; init; } }",
            "public partial record Patch<T> : IPropertyTracking<Model<T>> where T : class; public partial record Input<T> : IOptionalTracking<Patch<T>> where T : class;",
            "T? Item",
            "global::System.Collections.Generic.List<T> Items",
            "int Count"
        ),
        new(
            "a generic type of a value",
            "public class Model<T> where T : struct { public T Item { get; set; } public T? Other { get; set; } }",
            "public partial class Patch<T> : IPropertyTracking<Model<T>> where T : struct; public partial class Input<T> : IOptionalTracking<Patch<T>> where T : struct;",
            "T Item",
            "T? Other"
        ),
        new("a generic type without constraints", "public record Model<T> { public T? Item { get; init; } }", "public partial record Patch<T> : IPropertyTracking<Model<T>>; public partial record Input<T> : IOptionalTracking<Patch<T>>;", "T? Item"),
        new("the type arguments of a generic request", "public record Model<T> { public T? Item { get; init; } }", "public partial record Patch : IPropertyTracking<Model<Sample.Parts.Part>>; public partial record Input : IOptionalTracking<Patch>;", "global::Sample.Parts.Part? Item"),
        new("type arguments of a request that can be null", "public record Model<T> { public T Item { get; init; } = default!; }", "public partial record Patch : IPropertyTracking<Model<string?>>; public partial record Input : IOptionalTracking<Patch>;", "string? Item"),
        new(RecordStruct, "public record struct Model { public int Count { get; set; } }", "public partial record struct Patch : IPropertyTracking<Model>; public partial record struct Input : IOptionalTracking<Patch>;", "int Count"),
        new("a readonly record struct", "public record Unused;", "public record struct Model { public int Count { get; set; } } public readonly partial record struct Patch : IPropertyTracking<Model>; public readonly partial record struct Input : IOptionalTracking<Patch>;", "int Count"),
        new("a member an interface declares", "public interface IHaveCode { string Code { get; set; } } public record Model : IHaveCode { string IHaveCode.Code { get; set; } = \"\"; public int Count { get; init; } }", Both, "int Count"),
        new("a member of its own that has the name of a variable", "public record Model { public int Count { get; init; } }", "public partial record Patch : IPropertyTracking<Model> { public int value { get; init; } } public partial record Input : IOptionalTracking<Patch>;", "int Count"),
        new("a constructor parameter that has the name of a variable", "public record Model { public int Count { get; init; } }", "public partial record Patch(int value) : IPropertyTracking<Model>; public partial record Input : IOptionalTracking<Patch>;", "int Count"),
        new("a record struct that is both", "public record Unused;", "public record struct Model { public int Count { get; set; } } public partial record struct Patch : IPropertyTracking<Model>; public record struct Other { public int Size { get; set; } } public partial record struct Input : IPropertyTracking<Other>, IOptionalTracking<Patch>; public partial record struct Last : IOptionalTracking<Input>;", "int Count", "int Size"),
        new("a setter only the request can call", "public class Model { public int Id { get; private set; } public int Count { get; set; } }", BothClasses, "int Count"),
    ];

    public static IEnumerable<Func<Case>> Cases() => _cases.Select(static @case => (Func<Case>)( () => @case ));

    // A record struct of another assembly doesn't say that it is one, and is reported.
    public static IEnumerable<Func<Case>> CasesOfAnotherAssembly() => _cases.Where(static @case => @case.Name != RecordStruct).Select(static @case => (Func<Case>)( () => @case ));

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Compile_For_A_Type_Of_The_Project(Case @case)
    {
        var result = await Builder.AddSources(Types, Contracts(@case.Model), Requests(@case.Requests)).CompileAsync(TestContext.CancellationToken);

        await AssertTracked(result, @case);
    }

    [Test]
    [MethodDataSource(nameof(CasesOfAnotherAssembly))]
    public async Task Should_Compile_For_A_Type_Of_A_Referenced_Assembly(Case @case)
    {
        var contracts = await CompileReferencedAssembly("Sample.Contracts", [], Types + "\n" + Contracts(@case.Model), TestContext.CancellationToken);
        var result = await Builder.AddCompilationReferences(contracts).AddSources(Requests(@case.Requests)).CompileAsync(TestContext.CancellationToken);

        await AssertTracked(result, @case);
    }

    [Test]
    public async Task Should_Report_A_Record_Struct_Of_A_Referenced_Assembly()
    {
        var @case = _cases.Single(static z => z.Name == RecordStruct);
        var contracts = await CompileReferencedAssembly("Sample.Contracts", [], Types + "\n" + Contracts(@case.Model), TestContext.CancellationToken);
        var result = await Builder.AddCompilationReferences(contracts).AddSources(Requests(@case.Requests)).Build().GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(static z => z.Diagnostics).Select(static z => z.Id).Should().Contain("LPAD0005");
    }

    // Inside Sample.Requests each of these names is the class there, unless the generated code starts at the global namespace.
    [Test]
    [Arguments(Both + " [Mutable(typeof(Model))] public partial class ViewModel;")]
    [Arguments("public partial class System { public partial class Rocket { " + Both + " [Mutable(typeof(Model))] public partial class ViewModel; } }")]
    public async Task Should_Name_Every_Type_From_The_Global_Namespace(string requests)
    {
        var result = await Builder
                          .WithGenerator<MutableGenerator>()
                          .AddSources(
                               Types,
                               Contracts("public record Model { public global::System.DateTime? At { get; init; } public Sample.Parts.Shape Shape { get; init; } public Sample.Parts.Box<Sample.Parts.Part>? Box { get; init; } }"),
                               Requests(requests),
                               """
                               namespace Sample.Requests { public partial class System; public class Rocket; public class HotChocolate; public class Sample; public class Assigned; public class Optional; public class DateTime; public class Shape; }
                               """
                           )
                          .CompileAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(static z => z.Diagnostics).Should().BeEmpty();
        await Written(result).SelectMany(static tree => tree.Usings).Should().BeEmpty();
    }

    // The type has two generated parts, and [InheritFrom] gives it members that are tracked or set by hand otherwise.
    [Test]
    [Arguments("[InheritFrom(typeof(Own))] public partial record Patch : IPropertyTracking<Model>;")]
    [Arguments("[InheritFrom(typeof(Own))] public partial record Patch : IPropertyTracking<Model>; [InheritFrom(typeof(Own))] public partial record Input : IOptionalTracking<Patch>;")]
    public async Task Should_Compile_With_InheritFrom_On_The_Same_Type(string requests)
    {
        var result = await Builder
                          .WithGenerator<InheritFromGenerator>()
                          .AddSources(
                               Contracts("public record Own { public int Id { get; init; } public string Note { get; init; } = \"\"; } public record Model { public int Id { get; init; } public int Count { get; init; } }"),
                               Requests(requests)
                           )
                          .CompileAsync(TestContext.CancellationToken);

        await Properties(result, "Patch", "Assigned").Should().BeEquivalentTo(["int Count"]);
    }

    // What the input has from [InheritFrom] isn't optional, and Create sets it where the tracking type has it from there too.
    [Test]
    public async Task Should_Set_What_Both_Types_Have_From_InheritFrom()
    {
        var result = await Builder
                          .WithGenerator<InheritFromGenerator>()
                          .AddSources(
                               Contracts("public record Own { public int Id { get; init; } } public record Model { public int Id { get; init; } public int Count { get; init; } }"),
                               Requests("[InheritFrom(typeof(Own))] public partial record Patch : IPropertyTracking<Model>; [InheritFrom(typeof(Own))] public partial record Input : IOptionalTracking<Patch>;")
                           )
                          .CompileAsync(TestContext.CancellationToken);

        var type = result.Assembly!.GetType("Sample.Requests.Input", throwOnError: true)!;
        dynamic input = Activator.CreateInstance(type)!;
        type.GetProperty("Id")!.SetValue(input, 5);

        await ( (int)input.Create().Id ).Should().BeEqualTo(5);
    }

    // The value of the input's own member would be lost without a word: a tracked member is optional, and the input can't have both.
    [Test]
    public async Task Should_Not_Compile_Where_InheritFrom_Gives_The_Input_A_Tracked_Member()
    {
        var result = await Builder
                          .WithGenerator<InheritFromGenerator>()
                          .AddSources(
                               Contracts("public record Own { public int Count { get; init; } } public record Model { public int Count { get; init; } }"),
                               Requests("public partial record Patch : IPropertyTracking<Model>; [InheritFrom(typeof(Own))] public partial record Input : IOptionalTracking<Patch>;")
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.FinalDiagnostics.Where(static z => z.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).Select(static z => z.Id).Should().Contain("CS0102");
    }

    // The generators don't see each other's types: the name is all there is of one, and it is found as it is where the member is declared.
    [Test]
    [Arguments("Late.LateType? Late", "")]
    [Arguments("LateType? Late", "using Sample.Late;")]
    [Arguments("LateType Late", "using Sample.Late;")]
    [Arguments("LateType[]? Late", "using Sample.Late;")]
    [Arguments("Sample.Parts.Box<LateType>? Late", "using Sample.Late;")]
    [Arguments("LateKind Late", "using Sample.Late;")]
    [Arguments("LateKind? Late", "using Sample.Late;")]
    [Arguments("Alias? Late", "using Alias = Sample.Late.LateType;")]
    [Arguments("LateOfContracts? Late", "")]
    // Two types have the name: the one in the namespace of the request is nearer than the one its file imports.
    [Arguments("LateInBoth? Late", "using Sample.Late;")]
    public async Task Should_Find_A_Type_Another_Generator_Writes(string member, string imports)
    {
        var result = await Builder
                          .WithGenerator<InheritFromCompileTests.LateGenerator>()
                          .AddSources(
                               Types,
                               "#nullable enable\n" + imports + "\nnamespace Sample.Contracts { public record Model { public " + member + " { get; init; } = default!; } }",
                               Requests(Both + " public partial record Second(int Id) : IPropertyTracking<Model>;")
                           )
                          .CompileAsync(TestContext.CancellationToken);

        await Properties(result, "Patch", "Assigned").Should().HaveSingleItem();
        await Properties(result, "Input", "Optional").Should().HaveSingleItem();
    }

    // As a type argument it is written where the tracking type names the request, not where the member is.
    [Test]
    [Arguments("public record Model<T> { public int Count { get; init; } }", "Model<LateType>")]
    [Arguments("public record Model<T> { public T? Late { get; init; } }", "Model<LateType>")]
    [Arguments("public record Model<T> { public T Late { get; init; } = default!; }", "Model<LateKind>")]
    [Arguments("public class Outer<T> { public record Model { public T? Late { get; init; } } }", "Outer<LateType>.Model")]
    public async Task Should_Find_A_Type_Argument_Another_Generator_Writes(string contracts, string target)
    {
        var result = await Builder
                          .WithGenerator<InheritFromCompileTests.LateGenerator>()
                          .AddSources(
                               Contracts(contracts),
                               "using Sample.Late;\n" + Requests($"public partial record Patch : IPropertyTracking<{target}>;"),
                               Requests("public partial record Input : IOptionalTracking<Patch>;")
                           )
                          .CompileAsync(TestContext.CancellationToken);

        await Properties(result, "Patch", "Assigned").Should().HaveSingleItem();
        await Properties(result, "Input", "Optional").Should().HaveSingleItem();
    }

    [Test]
    public async Task Should_Give_An_Enum_Another_Generator_Writes_Its_Default()
    {
        var result = await Builder
                          .WithGenerator<InheritFromCompileTests.LateGenerator>()
                          .AddSources(
                               "using Sample.Late; namespace Sample.Contracts { public record Model { public LateKind Kind { get; init; } = LateKind.Second; } }",
                               Requests(Both)
                           )
                          .CompileAsync(TestContext.CancellationToken);

        dynamic input = Activator.CreateInstance(result.Assembly!.GetType("Sample.Requests.Input", throwOnError: true)!)!;
        var property = ( (object)input ).GetType().GetProperty("Kind")!;
        property.SetValue(input, Activator.CreateInstance(property.PropertyType, [null]));
        dynamic model = Activator.CreateInstance(result.Assembly.GetType("Sample.Contracts.Model", throwOnError: true)!)!;

        await ( (int)input.Create().ApplyChanges(model).Kind ).Should().BeEqualTo(0);
    }

    // What the tracking type tracks by hand and only it can set has no place on the input.
    [Test]
    public async Task Should_Leave_Out_What_Only_The_Tracking_Type_Can_Set()
    {
        var result = await Builder
                          .AddSources(
                               Contracts("public record Model { public int Count { get; init; } }"),
                               Requests("public partial record Patch : IPropertyTracking<Model> { public Assigned<int> Size { get; private set; } = Assigned<int>.Empty(0); } public partial record Input : IOptionalTracking<Patch>;")
                           )
                          .CompileAsync(TestContext.CancellationToken);

        await Properties(result, "Input", "Optional").Should().BeEquivalentTo(["int? Count"]);
    }

    // A GraphQL client can send null for a value that can't be null, since the optional input has to be nullable: the request gets its default.
    [Test]
    [Arguments("record", "#nullable enable")]
    [Arguments("record", "#nullable disable")]
    [Arguments("class", "#nullable enable")]
    [Arguments("class", "#nullable disable")]
    public async Task Should_Give_A_Value_That_Is_Sent_As_Null_Its_Default(string kind, string nullable)
    {
        var result = await Builder
                          .AddSources(
                               Types,
                               nullable + $$"""

                               namespace Sample.Contracts { public {{kind}} Model { public int Count { get; set; } = 3; public Sample.Parts.Shape Shape { get; set; } = Sample.Parts.Shape.Square; public System.Guid Id { get; set; } = System.Guid.NewGuid(); public int? Other { get; set; } = 4; } }
                               """,
                               Requests(kind == "record" ? Both : BothClasses)
                           )
                          .CompileAsync(TestContext.CancellationToken);

        dynamic input = Activator.CreateInstance(result.Assembly!.GetType("Sample.Requests.Input", throwOnError: true)!)!;
        foreach (var property in ( (object)input ).GetType().GetProperties())
        {
            // An Optional<T> made with a value has it, also where the value is null.
            property.SetValue(input, Activator.CreateInstance(property.PropertyType, [null]));
        }

        dynamic model = Activator.CreateInstance(result.Assembly.GetType("Sample.Contracts.Model", throwOnError: true)!)!;
        var changed = input.Create().ApplyChanges(model);

        await ( (int)changed.Count ).Should().BeEqualTo(0);
        await ( (int)changed.Shape ).Should().BeEqualTo(0);
        await ( (Guid)changed.Id ).Should().BeEqualTo(Guid.Empty);
        await ( (int?)changed.Other ).Should().BeNull();
    }

    [Test]
    [Arguments("public record Model { public string @event { get; init; } = \"\"; public int @class { get; init; } }", "Model")]
    [Arguments("public record Model(string @event, int @class);", "Model")]
    [Arguments("public class Model(string @event) { public string @event { get; } = @event; public int @class { get; set; } }", "Model")]
    [Arguments("public record @struct(string @event);", "@struct")]
    [Arguments("public record Model<T>(T? @event, Sample.Parts.Part[] Parts);", "Model<int>")]
    [Arguments("public class Outer<T> { public record Model(T? @event); }", "Outer<Sample.Parts.Part>.Model")]
    public async Task Should_Compile_A_View_Model(string model, string type)
    {
        var result = await Builder
                          .WithGenerator<MutableGenerator>()
                          .AddSources(Types, Contracts(model), Requests($"[Mutable(typeof({type}))] public partial class ViewModel;"))
                          .CompileAsync(TestContext.CancellationToken);

        await Properties(result, "ViewModel", null).Should().Contain(property => property.EndsWith(" @event", StringComparison.Ordinal));
    }

    private static async Task AssertTracked(GeneratorTestResults result, Case @case)
    {
        await result.Results.Values.SelectMany(static z => z.Diagnostics).Should().BeEmpty();
        await Written(result).SelectMany(static tree => tree.Usings).Should().BeEmpty();
        await Properties(result, null, "Assigned").Should().BeEquivalentTo(@case.Tracked);
        await Properties(result, null, "Optional").Select(static z => z.Split(' ')[^1]).Should().BeEquivalentTo(@case.Tracked.Select(static z => z.Split(' ')[^1]));
    }

    private static IEnumerable<CompilationUnitSyntax> Written(GeneratorTestResults result) =>
        result.Results.Values.SelectMany(static z => z.SyntaxTrees).Select(static tree => (CompilationUnitSyntax)tree.GetRoot());

    // The properties of the type that has the name, or of any, whose type is generic and has the wrapper's name: the type in it, and the property's name.
    private static string[] Properties(GeneratorTestResults result, string? type, string? wrapper) =>
        [
            .. Written(result)
              .SelectMany(static tree => tree.DescendantNodes().OfType<PropertyDeclarationSyntax>())
              .Where(property => type is null || property.Parent is TypeDeclarationSyntax parent && parent.Identifier.ValueText == type)
              .Select(property => ( property, inner: wrapper is null ? property.Type : property.Type is QualifiedNameSyntax  { Right: GenericNameSyntax generic } && generic.Identifier.ValueText == wrapper ? generic.TypeArgumentList.Arguments[0] : null ))
              .Where(static z => z.inner is { })
              .Select(static z => z.inner + " " + z.property.Identifier.Text),
        ];

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        Builder = Builder
                 .WithGenerator<PropertyTrackingGenerator>()
                 .WithGenerator<GraphqlOptionalPropertyTrackingGenerator>()
                 .AddReferences(typeof(IOptionalTracking<>), typeof(Optional<>), typeof(IPropertyTracking<>), typeof(System.Text.Json.JsonSerializer), typeof(List<>));
    }

    private static string Contracts(string source) => "#nullable enable\nnamespace Sample.Contracts\n{\n    " + source + "\n}\n";

    private static string Requests(string source) =>
        "#nullable enable\nusing Rocket.Surgery.LaunchPad.Foundation;\nusing Rocket.Surgery.LaunchPad.HotChocolate;\nusing Sample.Contracts;\nnamespace Sample.Requests\n{\n    " + source + "\n}\n";
}
