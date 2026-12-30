using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Analyzers;
using Rocket.Surgery.LaunchPad.Analyzers.Validation;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.HotChocolate;
using Rocket.Surgery.LaunchPad.Tests;

namespace Analyzers.Tests;

/// <summary>
///     Times property tracking, optional tracking, InheritFrom and Mutable over a project of <see cref="Types" /> files, each declaring a model
///     and one type for each generator. Explicit: it measures, and asserts nothing beyond the generators running cleanly.
/// </summary>
[Explicit]
[NotInParallel]
public class GeneratorBenchmarkTests
{
    private const int Types = 40;

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    [Test]
    public async Task Benchmark_Generators()
    {
        var baseline = Compilation();
        var unrelatedTree = baseline.SyntaxTrees.Single(t => t.FilePath == "Unrelated.cs");
        var unrelated = baseline.ReplaceSyntaxTree(unrelatedTree, Parse("Unrelated.cs", "namespace Perf { public static class Unrelated { public const int Value = 2; } }"));
        var modelTree = baseline.SyntaxTrees.Single(t => t.FilePath == "Type0.cs");
        var input = baseline.ReplaceSyntaxTree(modelTree, Parse("Type0.cs", Source(0, extraProperty: true)));

        IIncrementalGenerator[] generators =
            [new PropertyTrackingGenerator(), new GraphqlOptionalPropertyTrackingGenerator(), new InheritFromGenerator(), new MutableGenerator()];
        // Before generation only the members the generators write are missing; any unresolved name is a broken setup.
        await baseline.GetDiagnostics().Where(d => d.Id is "CS0234" or "CS0246").Select(d => d.ToString()).ToArray().Should().BeEmpty();
        var measurements = new List<GeneratorBenchmark.Measurement>();
        foreach (var generator in generators)
        {
            var result = Driver(generator).RunGenerators(baseline).GetRunResult();
            await result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
            await result.GeneratedTrees.Length.Should().BeGreaterThan(0);
            measurements.AddRange(GeneratorBenchmark.Measure(generator.GetType().Name, () => Driver(generator), baseline, unrelated, input));
        }

        GeneratorBenchmark.Report($"Analyzers ({Types} types)", measurements);
    }

    /// <summary>
    ///     Function validators over members their types declare, and over members <c>[InheritFrom]</c> writes, which are read with a compilation
    ///     that has them.
    /// </summary>
    [Test]
    public async Task Benchmark_Function_Validators()
    {
        var measurements = new List<GeneratorBenchmark.Measurement>();
        foreach (var target in (string[])["Model", "Request"])
        {
            var functions = Enumerable.Range(0, Types).Select(i => Parse($"Rules{i}.cs", Function(i, target)));
            var baseline = Compilation().AddSyntaxTrees(functions);
            var unrelatedTree = baseline.SyntaxTrees.Single(t => t.FilePath == "Unrelated.cs");
            var unrelated = baseline.ReplaceSyntaxTree(unrelatedTree, Parse("Unrelated.cs", "namespace Perf { public static class Unrelated { public const int Value = 2; } }"));
            var modelTree = baseline.SyntaxTrees.Single(t => t.FilePath == "Type0.cs");
            var input = baseline.ReplaceSyntaxTree(modelTree, Parse("Type0.cs", Source(0, extraProperty: true)));
            var result = Driver(new ValidatorGenerator()).RunGenerators(baseline).GetRunResult();
            await result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
            await result.GeneratedTrees.Length.Should().BeGreaterThan(Types);
            measurements.AddRange(GeneratorBenchmark.Measure($"{nameof(ValidatorGenerator)} ({target})", () => Driver(new ValidatorGenerator()), baseline, unrelated, input));
        }

        GeneratorBenchmark.Report($"Function validators ({Types} types)", measurements);
    }

    private static string Function(int i, string target) => $$"""
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;

        namespace Perf.Rockets{{i}}
        {
            public static partial class Rules{{i}}
            {
                private static void Validate(IValidationBuilder<{{target}}{{i}}> v)
                {
                    v.Ensure(x => x.SerialNumber).NotEmpty().MaxLength(20).Must((model, number) => model.Type > 0 || number.Length > 3);
                    v.Ensure(x => x.Type).GreaterThan(0);
                }
            }
        }
        """;

    private static GeneratorDriver Driver(IIncrementalGenerator generator) =>
        CSharpGeneratorDriver.Create([generator.AsSourceGenerator()], parseOptions: ParseOptions);

    internal static SyntaxTree Parse(string path, string source) => CSharpSyntaxTree.ParseText(source, ParseOptions, path);

    // What the sources use, plus everything the test process has loaded (the framework).
    internal static MetadataReference[] References() =>
        [
            .. AppDomain
                        .CurrentDomain.GetAssemblies()
                        .Concat(
                             [
                                 typeof(IPropertyTracking<>).Assembly,
                                 typeof(IOptionalTracking<>).Assembly,
                                 typeof(Keryx.IRequest<>).Assembly,
                                 typeof(ActivatorUtilities).Assembly,
                                 typeof(HotChocolate.Types.ErrorAttribute<>).Assembly,
                             ]
                         )
                        .Where(a => !a.IsDynamic && a.Location.Length > 0)
                        .Distinct()
                        .Select(a => (MetadataReference)MetadataReference.CreateFromFile(a.Location)),
        ];

    internal static CSharpCompilation Compilation(int types = Types) =>
        CSharpCompilation.Create(
            "Perf",
            [
                .. Enumerable.Range(0, types).Select(i => Parse($"Type{i}.cs", Source(i, extraProperty: false))),
                Parse("Unrelated.cs", "namespace Perf { public static class Unrelated { public const int Value = 1; } }"),
            ],
            References(),
            new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
        );

    internal static string Source(int i, bool extraProperty) => $$"""
        using System;
        using System.Collections.Generic;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.HotChocolate;
        using Keryx;

        namespace Perf.Rockets{{i}}
        {
            public partial record Model{{i}}
            {
                public Guid Id { get; init; }
                public string SerialNumber { get; set; } = "";
                public int Type { get; set; }
                public DateTimeOffset Planned { get; set; }
                public IReadOnlyList<string> Tags { get; set; } = [];
                {{( extraProperty ? "public long Extra { get; set; }" : "" )}}
            }

            [InheritFrom(typeof(Model{{i}}))]
            public partial record Request{{i}} : IRequest<Model{{i}}>
            {
                public Guid Other { get; init; }
            }

            public partial record Patch{{i}} : IPropertyTracking<Model{{i}}>, IRequest<Model{{i}}>
            {
                public Guid Id { get; init; }
                {{( extraProperty ? "public long PatchExtra { get; set; }" : "" )}}
            }

            public partial record Graph{{i}} : IOptionalTracking<Patch{{i}}>
            {
                public Guid Id { get; init; }
            }

            [Mutable(typeof(Model{{i}}))]
            public partial class Model{{i}}ViewModel;
        }
        """;
}
