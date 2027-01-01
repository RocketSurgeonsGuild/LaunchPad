using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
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
///     What the generators and analyzers allocate in a project of <see cref="Files" /> files they have nothing to do with. That is what most files of
///     an application are, and it grows with the project. Allocations are checked and not time, as they hardly change from one run or computer to
///     the next. What a generator may not do again after an edit is in <see cref="GeneratorCachingTests" />; this is what the rest costs.
/// </summary>
/// <remarks>
///     A limit is about a quarter above what was measured. Raise one only for something that is worth it in every edit of an application's source, and
///     say so in the pull request. Look first for what reads the types of a project without <c>CreateDeclarationProvider</c> or <c>MayHave</c>.
/// </remarks>
[NotInParallel]
public class AllocationLimitTests
{
    private const int Files = 200;

    // What an analyzer may allocate beyond what binding the project takes, which .NET's own analyzers need as well. One alone can't be measured
    // to less than some 200 KB.
    private const int AnalyzerLimit = 2_500;
    private const int AllAnalyzersLimit = 7_500;

    // What the generator of validators may allocate after an edit of a declaration where validation is off, in KB.
    private const int OffLimit = 800;

    // The least of them counts, as the first has what is made once for all projects.
    private const int Rounds = 3;

    /// <summary>The limits of a generator in KB.</summary>
    /// <param name="First">The first run, as in a build.</param>
    /// <param name="Body">After an edit in the body of a method.</param>
    /// <param name="Declaration">After a property was added to a type.</param>
    private sealed record Limit(int First, int Body, int Declaration);

    private static readonly Dictionary<Type, Limit> Limits = new()
    {
        [typeof(MinimalApiGenerator)] = new(First: 3_100, Body: 1_100, Declaration: 3_250),
        [typeof(ControllerGenerator)] = new(First: 3_000, Body: 1_100, Declaration: 1_650),
        [typeof(GrpcServiceGenerator)] = new(First: 2_750, Body: 1_100, Declaration: 1_650),
        [typeof(GraphQLMutationGenerator)] = new(First: 2_750, Body: 1_100, Declaration: 1_650),
        [typeof(GrpcProtoServiceGenerator)] = new(First: 3_200, Body: 1_400, Declaration: 2_000),
        [typeof(OpenApiDocumentsGenerator)] = new(First: 2_700, Body: 800, Declaration: 1_700),
        [typeof(PatchHandlerGenerator)] = new(First: 1_800, Body: 700, Declaration: 700),
        [typeof(AuthorizationRefusalGenerator)] = new(First: 1_900, Body: 600, Declaration: 800),
        [typeof(IdempotentRequestGenerator)] = new(First: 2_050, Body: 600, Declaration: 950),
        [typeof(ValidationResultGenerator)] = new(First: 1_900, Body: 600, Declaration: 800),
        [typeof(ServerSentEventsGenerator)] = new(First: 2_000, Body: 850, Declaration: 3_000),
        [typeof(SignalRGenerator)] = new(First: 2_000, Body: 850, Declaration: 3_000),
        [typeof(AzureServiceBusGenerator)] = new(First: 2_750, Body: 1_650, Declaration: 3_050),
        [typeof(EventGenerator)] = new(First: 1_700, Body: 750, Declaration: 750),
        [typeof(EventHostsGenerator)] = new(First: 2_000, Body: 950, Declaration: 950),
        [typeof(InheritFromGenerator)] = new(First: 2_100, Body: 1_100, Declaration: 1_100),
        [typeof(MutableGenerator)] = new(First: 1_850, Body: 800, Declaration: 800),
        [typeof(PropertyTrackingGenerator)] = new(First: 1_950, Body: 300, Declaration: 850),
        [typeof(GraphqlOptionalPropertyTrackingGenerator)] = new(First: 1_950, Body: 300, Declaration: 850),
        [typeof(JsonContextManifestGenerator)] = new(First: 2_850, Body: 750, Declaration: 1_700),
        [typeof(JsonEnumConverterGenerator)] = new(First: 1_600, Body: 650, Declaration: 650),
        [typeof(ValidatorGenerator)] = new(First: 7_500, Body: 1_250, Declaration: 5_950),
        [typeof(DomainPrimitiveGenerator)] = new(First: 4_050, Body: 750, Declaration: 1_750),
        [typeof(PrimitiveRegistryGenerator)] = new(First: 4_800, Body: 900, Declaration: 2_300),
    };

    public static IEnumerable<Func<GeneratorCachingTests.Case>> Cases() => GeneratorCachingTests.Table.Select(static z => (Func<GeneratorCachingTests.Case>)( () => z ));

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Keep_A_Generator_Within_Its_Limits(GeneratorCachingTests.Case test)
    {
        await Limits.Keys.Should().Contain(test.Generator);
        var limit = Limits[test.Generator];

        var (first, body, declaration) = Generate(test);

        Console.WriteLine($"{test.Generator.Name}: {first:0} KB, {body:0} KB after an edit in a method, {declaration:0} KB after one of a declaration");
        await first.Should().BeLessThan(limit.First);
        await body.Should().BeLessThan(limit.Body);
        await declaration.Should().BeLessThan(limit.Declaration);
    }

    // A generator of a feature that is off has nothing to read, and costs what Roslyn takes to ask it about each declaration.
    [Test]
    public async Task Should_Read_Nothing_Where_Validation_Is_Off()
    {
        var test = GeneratorCachingTests.Table.Single(static z => z.Generator == typeof(ValidatorGenerator));

        var (first, _, declaration) = Generate(test, "LAUNCHPAD_NO_VALIDATION");

        Console.WriteLine($"Validation is off: {first:0} KB, {declaration:0} KB after an edit of a declaration");
        await declaration.Should().BeLessThan(OffLimit);
    }

    [Test]
    public async Task Should_Keep_The_Analyzers_Within_Their_Limits()
    {
        DiagnosticAnalyzer[] analyzers = [.. Analyzers().Select(static z => (DiagnosticAnalyzer)Activator.CreateInstance(z)!)];
        await analyzers.Should().NotBeEmpty();
        var binding = Analyze([new Binding()]);

        var each = analyzers.Select(z => (z.GetType().Name, Allocated: Analyze([new Binding(), z]) - binding)).ToArray();
        var all = Analyze([new Binding(), .. analyzers]) - binding;

        foreach (var (name, allocated) in each) Console.WriteLine($"{name}: {allocated:0} KB");
        Console.WriteLine($"All: {all:0} KB");
        await each.Where(static z => z.Allocated > AnalyzerLimit).Should().BeEmpty();
        await all.Should().BeLessThan(AllAnalyzersLimit);
    }

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER"]);

    private static string Plain(int index, string statement = "", string member = "") => $$"""
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading.Tasks;

        namespace Plain.Area{{index % 20}}
        {
            /// <summary>A type no generator has anything to do with.</summary>
            [Serializable]
            public class Thing{{index}}
            {
                private readonly List<string> names = [];
                [Obsolete("Old")] public string? Name { get; set; }
                public int Count => names.Count;
                public DateTimeOffset At { get; init; }
                {{member}}

                public async Task<int> Add(string name, int times)
                {
                    {{statement}}
                    for (var i = 0; i < times; i++) names.Add(name + i);
                    await Task.Yield();
                    return names.Where(z => z.Length > 2).Select(z => z.Length).Sum();
                }
            }

            public record Data{{index}}(Guid Id, string Title, IReadOnlyList<int> Values);
            public interface IThing{{index}} { Task<Data{{index}}> Find(Guid id); }
            public enum State{{index}} { None, Started, Done }
        }
        """;

    private static readonly SyntaxTree[] PlainFiles = [.. Enumerable.Range(0, Files).Select(z => Parse($"Plain{z}.cs", Plain(z)))];

    private static SyntaxTree Parse(string file, string source) => CSharpSyntaxTree.ParseText(source, ParseOptions, file);

    private static CSharpCompilation Project(SyntaxTree[] plain, params SyntaxTree[] others) =>
        CSharpCompilation.Create("Sample", [.. others, .. plain], GeneratorCachingTests.References, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    private static IEnumerable<Type> Analyzers() =>
        new[] { typeof(MinimalApiGenerator).Assembly, typeof(DomainPrimitiveGenerator).Assembly }
           .SelectMany(z => z.GetTypes())
           .Where(z => !z.IsAbstract && z.IsSubclassOf(typeof(DiagnosticAnalyzer)) && !z.IsSubclassOf(typeof(DiagnosticSuppressor)));

    // The attributes of the source come from the other generators, which read nothing. Those of Primitives come from the one that reads the most.
    private static IEnumerable<Type> Generators(Type generator) =>
        new[] { typeof(AttributesGenerator), typeof(EventAttributesGenerator), generator }
           .Concat(generator == typeof(PrimitiveRegistryGenerator) ? [typeof(DomainPrimitiveGenerator)] : [])
           .Distinct();

    private static (double First, double Body, double Declaration) Generate(GeneratorCachingTests.Case test, params string[] symbols)
    {
        var options = ParseOptions.WithPreprocessorSymbols((IEnumerable<string>)[.. ParseOptions.PreprocessorSymbolNames, .. symbols]);
        SyntaxTree[] plain = symbols.Length == 0 ? PlainFiles : [.. PlainFiles.Select(z => z.WithRootAndOptions(z.GetRoot(), options))];
        (double First, double Body, double Declaration) least = (double.MaxValue, double.MaxValue, double.MaxValue);
        for (var round = 0; round < Rounds; round++)
        {
            var compilation = Project(plain, [Read("Declaration.cs", test.Source), .. test.Others.Select((z, i) => Read($"Other{i}.cs", z))]);
            GeneratorDriver driver = CSharpGeneratorDriver.Create(Generators(test.Generator).Select(static z => ( (IIncrementalGenerator)Activator.CreateInstance(z)! ).AsSourceGenerator()), parseOptions: options);
            var first = Allocated(() => driver = driver.RunGenerators(compilation));
            var bodyTree = Read("Plain0.cs", Plain(0, statement: "times++;"));
            var body = compilation.ReplaceSyntaxTree(plain[0], bodyTree);
            var second = Allocated(() => driver = driver.RunGenerators(body));
            var declaration = body.ReplaceSyntaxTree(bodyTree, Read("Plain0.cs", Plain(0, member: "public int Added { get; set; }")));
            var third = Allocated(() => driver = driver.RunGenerators(declaration));
            least = (Math.Min(least.First, first), Math.Min(least.Body, second), Math.Min(least.Declaration, third));
        }
        return least;

        SyntaxTree Read(string file, string source) => CSharpSyntaxTree.ParseText(source, options, file);
    }

    private static double Analyze(ImmutableArray<DiagnosticAnalyzer> analyzers)
    {
        var least = double.MaxValue;
        for (var round = 0; round < Rounds; round++)
        {
            var run = Project(PlainFiles).WithAnalyzers(analyzers, new CompilationWithAnalyzersOptions(new AnalyzerOptions([]), null, concurrentAnalysis: false, logAnalyzerExecutionTime: false));
            least = Math.Min(least, Allocated(() => run.GetAnalysisResultAsync(CancellationToken.None).GetAwaiter().GetResult()));
        }
        return least;
    }

    private static double Allocated(Action run)
    {
        var before = GC.GetTotalAllocatedBytes(precise: true);
        run();
        return ( GC.GetTotalAllocatedBytes(precise: true) - before ) / 1024d;
    }

    /// <summary>Has the compiler bind every method body and attribute, as .NET's own analyzers do in each project, so no analyzer is charged for that.</summary>
    // Without the attribute, as no compiler may load it: only this test runs it.
#pragma warning disable RS1001
    private sealed class Binding : DiagnosticAnalyzer
#pragma warning restore RS1001
    {
        private static readonly DiagnosticDescriptor Rule = new("TEST0001", "Binds", "Binds", "Test", DiagnosticSeverity.Hidden, true);
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterOperationAction(static _ => { }, OperationKind.Invocation, OperationKind.ObjectCreation);
            context.RegisterSymbolAction(static z => z.Symbol.GetAttributes(), SymbolKind.NamedType, SymbolKind.Method, SymbolKind.Property);
        }
    }
}
