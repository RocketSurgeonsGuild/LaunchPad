using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Serilog.Core;

namespace Api.Generators.Tests;

/// <summary>
///     Describes a project of a test, with the names and the results of the harness's <see cref="GeneratorTestContextBuilder" />. The harness makes
///     Roslyn's services and reads every referenced assembly again for each project, which was most of what these tests took, and emits each one.
///     Here all projects share both, and only <see cref="TestProject.EmitAsync" /> writes an assembly.
/// </summary>
public sealed record TestProjectBuilder
{
    private static readonly ConcurrentDictionary<string, MetadataReference> _shared = new(StringComparer.Ordinal);

    private readonly string _name;
    private ImmutableArray<string> _sources = [];
    private ImmutableHashSet<MetadataReference> _references = [];
    private ImmutableArray<IIncrementalGenerator> _generators = [];
    private ImmutableArray<DiagnosticAnalyzer> _analyzers = [];
    private ImmutableArray<CodeFixProvider> _codeFixes = [];
    private ImmutableArray<AdditionalText> _additionalTexts = [];
    private ImmutableHashSet<string> _ignoredFiles = [];
    private ImmutableDictionary<string, string> _globalOptions = [];
    private ImmutableDictionary<string, ImmutableDictionary<string, string>> _fileOptions = [];
    private CSharpParseOptions _parseOptions = CSharpParseOptions.Default;

    private TestProjectBuilder(string name) => _name = name;

    /// <summary>A project without any references.</summary>
    public static TestProjectBuilder Create(string name) => new(name);

    /// <summary>
    ///     The one reference of the test run to a file. Compilations that use the same references share the symbols Roslyn reads from them; a
    ///     reference of its own to the core library makes a compilation read all of them again.
    /// </summary>
    public static MetadataReference Reference(string path) => _shared.GetOrAdd(path, static path => MetadataReference.CreateFromFile(path));

    public TestProjectBuilder WithLanguageVersion(LanguageVersion version) => this with { _parseOptions = _parseOptions.WithLanguageVersion(version) };

    public TestProjectBuilder AddPreprocessorSymbol(string symbol) => this with { _parseOptions = _parseOptions.WithPreprocessorSymbols(_parseOptions.PreprocessorSymbolNames.Append(symbol)) };

    public TestProjectBuilder AddSources(params string[] sources) => this with { _sources = _sources.AddRange(sources) };

    public TestProjectBuilder AddReferences(params Assembly[] assemblies) => AddReferences([.. assemblies.Select(assembly => Reference(assembly.Location))]);

    public TestProjectBuilder AddReferences(params MetadataReference[] references) => this with { _references = _references.Union(references) };

    public TestProjectBuilder WithGenerator<TGenerator>() where TGenerator : IIncrementalGenerator, new() => this with { _generators = _generators.Add(new TGenerator()) };

    public TestProjectBuilder WithAnalyzer<TAnalyzer>() where TAnalyzer : DiagnosticAnalyzer, new() => this with { _analyzers = _analyzers.Add(new TAnalyzer()) };

    public TestProjectBuilder WithCodeFix<TProvider>() where TProvider : CodeFixProvider, new() => this with { _codeFixes = _codeFixes.Add(new TProvider()) };

    public TestProjectBuilder AddAdditionalText(string path, string text) => this with { _additionalTexts = _additionalTexts.Add(new TestAdditionalText(path, text)) };

    /// <summary>Sets an option of the whole project, such as an MSBuild property the compiler sees.</summary>
    /// <exception cref="NotSupportedException">The key is a <c>dotnet_diagnostic.*</c> or <c>generated_code</c>, which nothing here would read.</exception>
    public TestProjectBuilder AddGlobalOption(string key, string value) => this with { _globalOptions = _globalOptions.SetItem(Supported(key), value) };

    /// <summary>Sets an option of one file, such as the metadata of an additional file.</summary>
    /// <exception cref="NotSupportedException">The key is a <c>dotnet_diagnostic.*</c> or <c>generated_code</c>, which nothing here would read.</exception>
    public TestProjectBuilder AddOption(string path, string key, string value) =>
        this with { _fileOptions = _fileOptions.SetItem(path, _fileOptions.GetValueOrDefault(path, []).SetItem(Supported(key), value)) };

    /// <summary>Leaves a generated file out of the results, but not out of the compilation.</summary>
    public TestProjectBuilder IgnoreOutputFile(string path) => this with { _ignoredFiles = _ignoredFiles.Add(path) };

    private static string Supported(string key) =>
        key.StartsWith("dotnet_diagnostic.", StringComparison.OrdinalIgnoreCase) || key.Equals("generated_code", StringComparison.OrdinalIgnoreCase)
            ? throw new NotSupportedException($"{key} would have to be an option of the compilation as well.")
            : key;

    public TestProject Build()
    {
        // The workspace's own services are the ones every workspace of the process shares.
        var id = ProjectId.CreateNewId(_name);
        var solution = new AdhocWorkspace()
                      .CurrentSolution
                      .AddProject(id, _name, _name, LanguageNames.CSharp)
                      .WithProjectCompilationOptions(id, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                      .WithProjectParseOptions(id, _parseOptions)
                      .AddMetadataReferences(id, _references);
        foreach (var (index, source) in _sources.Index())
        {
            solution = solution.AddDocument(DocumentId.CreateNewId(id), $"Input{index}.cs", SourceText.From(source, Encoding.UTF8));
        }

        foreach (var text in _additionalTexts) solution = solution.AddAdditionalDocument(DocumentId.CreateNewId(id), text.Path, text.GetText()!);

        var information = new TestProjectInformation(
            Logger.None,
            solution.GetProject(id)!,
            _analyzers.ToImmutableDictionary(analyzer => analyzer.GetType()),
            [],
            _generators.ToImmutableDictionary(generator => generator.GetType()),
            _codeFixes.ToImmutableDictionary(provider => provider.GetType()),
            []
        );
        return new(information, _parseOptions, _additionalTexts, _globalOptions, _fileOptions, _ignoredFiles);
    }

    private sealed class TestAdditionalText(string path, string text) : AdditionalText
    {
        private readonly SourceText _text = SourceText.From(text, Encoding.UTF8);

        public override string Path => path;

        public override SourceText GetText(CancellationToken cancellationToken = default) => _text;
    }
}

/// <summary>A project of a test, made by a <see cref="TestProjectBuilder" />.</summary>
public sealed class TestProject(
    TestProjectInformation information,
    CSharpParseOptions parseOptions,
    ImmutableArray<AdditionalText> additionalTexts,
    ImmutableDictionary<string, string> globalOptions,
    ImmutableDictionary<string, ImmutableDictionary<string, string>> fileOptions,
    ImmutableHashSet<string> ignoredFiles
)
{
    /// <summary>
    ///     Runs the generators, each on the sources alone, then the analyzers and the code fixes on all of it. No assembly is emitted, so
    ///     <see cref="GeneratorTestResults.Assembly" /> and <see cref="GeneratorTestResults.MetadataReference" /> are null.
    /// </summary>
    public async Task<GeneratorTestResults> GenerateAsync(CancellationToken cancellationToken)
    {
        var input = (CSharpCompilation)( await information.SourceProject.GetCompilationAsync(cancellationToken) )!;
        var options = new TestOptionsProvider(globalOptions, fileOptions);
        var inputDiagnostics = input.GetDiagnostics(cancellationToken);
        var final = input;
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        var results = ImmutableDictionary.CreateBuilder<Type, GeneratorTestResult>();
        foreach (var (type, generator) in information.IncrementalGenerators)
        {
            var driver = CSharpGeneratorDriver.Create([generator.AsSourceGenerator()], additionalTexts, parseOptions, options)
                                              .RunGeneratorsAndUpdateCompilation(input, out var output, out var reported, cancellationToken);
            var trees = output.SyntaxTrees.Except(input.SyntaxTrees).ToArray();
            final = final.AddSyntaxTrees(trees);
            diagnostics.AddRange(reported);
            results.Add(
                type,
                new((CSharpCompilation)output, reported, [.. trees.Where(tree => !ignoredFiles.Any(tree.FilePath.Contains))]) { Driver = driver, DriverRunResult = driver.GetRunResult() }
            );
        }

        diagnostics.AddRange(final.GetDiagnostics(cancellationToken));
        var analyzerResults = ImmutableDictionary<Type, AnalyzerTestResult>.Empty;
        if (!information.Analyzers.IsEmpty)
        {
            var analysis = await final.WithAnalyzers([.. information.Analyzers.Values], new AnalyzerOptions(additionalTexts, options)).GetAnalysisResultAsync(cancellationToken);
            diagnostics.AddRange(analysis.GetAllDiagnostics());
            analyzerResults = information.Analyzers.ToImmutableDictionary(pair => pair.Key, pair => new AnalyzerTestResult(analysis.GetAllDiagnostics(pair.Value)));
        }

        var result = new GeneratorTestResults(
            "",
            information,
            input,
            inputDiagnostics,
            input.SyntaxTrees,
            additionalTexts,
            [],
            DiagnosticSeverity.Info,
            parseOptions,
            globalOptions,
            fileOptions,
            results.ToImmutable(),
            analyzerResults,
            [],
            [],
            [],
            final,
            diagnostics.ToImmutable(),
            null,
            null
        );
        foreach (var provider in information.CodeFixProviders.Values) result = await result.AddCodeFix(provider, cancellationToken);
        return result;
    }

    /// <summary>Compiles the project with what its generators write, for another project to reference.</summary>
    /// <exception cref="InvalidOperationException">It doesn't compile.</exception>
    public async Task<MetadataReference> EmitAsync(CancellationToken cancellationToken)
    {
        var result = await GenerateAsync(cancellationToken);
        GeneratorTest.AssertCompiles(result);
        using var stream = new MemoryStream();
        var emitted = result.FinalCompilation.Emit(stream, cancellationToken: cancellationToken);
        return !emitted.Success
            ? throw new InvalidOperationException("The project was not emitted:\n" + string.Join("\n", emitted.Diagnostics))
            : (MetadataReference)MetadataReference.CreateFromImage(stream.ToArray());
    }

    private sealed class TestOptionsProvider(ImmutableDictionary<string, string> global, ImmutableDictionary<string, ImmutableDictionary<string, string>> files) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new Options(global);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => Of(tree.FilePath);

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => Of(textFile.Path);

        private AnalyzerConfigOptions Of(string path) => files.TryGetValue(path, out var own) ? new Options(global.SetItems(own)) : GlobalOptions;

        private sealed class Options(ImmutableDictionary<string, string> values) : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value) => values.TryGetValue(key, out value);
        }
    }
}
