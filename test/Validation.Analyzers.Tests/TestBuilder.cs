using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Analyzers;

namespace Validation.Analyzers.Tests;

/// <summary>
///     The compilations the tests run the generator and the analyzers on: an application that references Validation, and with
///     <c>services</c> the dependency injection abstractions and Microsoft.Extensions.Options, which the registration and the options
///     validation are written for.
/// </summary>
internal static class TestBuilder
{
    public const string RegistrationFile = "LaunchPadValidators.g.cs";

    public static GeneratorTestContextBuilder Create(bool services = false)
    {
        var builder = GeneratorTestContextBuilder
                     .Create()
                     .WithProjectName("Application")
                     .WithLanguageVersion(LanguageVersion.Preview)
                     .AddReferences(typeof(IValidator<>).Assembly)
                     .AddReferences(Framework);
        return services ? builder.AddReferences(typeof(IServiceCollection).Assembly, typeof(IValidateOptions<>).Assembly) : builder;
    }

    /// <summary>The assemblies of the shared framework, as an application compiles against them.</summary>
    public static IReadOnlyCollection<string> Framework { get; } =
    [
        .. ( (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")! )
          .Split(Path.PathSeparator)
          .Where(static z => Path.GetFileName(z) is { } name && ( name.StartsWith("System.", StringComparison.Ordinal) || name is "netstandard.dll" or "mscorlib.dll" ))
          .Where(static z => Path.GetDirectoryName(z) == Path.GetDirectoryName(typeof(object).Assembly.Location)),
    ];

    /// <summary>Runs the generator on <paramref name="source" />.</summary>
    public static Task<GeneratorTestResults> Generate(string source, bool services = false, params string[] others) =>
        Create(services)
           .WithGenerator<ValidatorGenerator>()
           .AddSources(["#nullable enable\n" + source, .. others,])
           .Build()
           .GenerateAsync(TestContext.Current!.Execution.CancellationToken);

    /// <summary>Runs <typeparamref name="TAnalyzer" /> on <paramref name="source" />, and <typeparamref name="TFix" /> on what it reports.</summary>
    public static Task<GeneratorTestResults> Fix<TAnalyzer, TFix>(string source)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new() =>
        Create()
           .AddSource("Input.cs", "#nullable enable\n" + source)
           .WithAnalyzer<TAnalyzer>()
           .WithCodeFix<TFix>()
           .Build()
           .GenerateAsync(TestContext.Current!.Execution.CancellationToken);

    /// <summary>
    ///     Runs the generator, then <typeparamref name="TAnalyzer" /> on what it wrote and <typeparamref name="TFix" /> on what that reports.
    /// </summary>
    public static Task<GeneratorTestResults> GenerateAndFix<TAnalyzer, TFix>(string source)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TFix : CodeFixProvider, new() =>
        Create(true)
           .WithGenerator<ValidatorGenerator>()
           .AddSource("Input.cs", "#nullable enable\n" + source)
           .WithAnalyzer<TAnalyzer>()
           .WithCodeFix<TFix>()
           .Build()
           .GenerateAsync(TestContext.Current!.Execution.CancellationToken);

    /// <summary>Checks that what the generator wrote compiles without an error or a warning.</summary>
    public static async Task ShouldCompileCleanly(this GeneratorTestResults result)
    {
        var problems = result.FinalCompilation
                             .GetDiagnostics()
                             .Where(static z => z.Severity >= DiagnosticSeverity.Warning)
                             // assembly version unification, which the .NET SDK leaves out of every build too (NoWarn)
                             .Where(static z => z.Id is not ( "CS1701" or "CS1702" ))
                             .Select(static z => z.ToString())
                             .ToArray();
        await Assert.That(problems).IsEmpty();
    }

    /// <summary>
    ///     What a snapshot shows of an analyzer run: the LPAD diagnostics it reported, in source order, and each fix offered on them with the
    ///     source as that fix alone leaves it.
    /// </summary>
    public static async Task<object> Describe(GeneratorTestResults results)
    {
        var reported = results
                      .AnalyzerResults.Values.SelectMany(static z => z.Diagnostics)
                      .Where(static z => z.Id.StartsWith("LPAD", StringComparison.Ordinal) || z.Id == "AD0001")
                      .GroupBy(static z => (z.Id, z.Location.SourceSpan))
                      .Select(static z => z.First())
                      .OrderBy(static z => z.Location.SourceSpan.Start)
                      .Select(
                           static z => new
                           {
                               z.Id,
                               z.Severity,
                               Location = z.Location.GetLineSpan().ToString(),
                               Source = z.Location.SourceTree?.GetText().ToString(z.Location.SourceSpan),
                               Message = z.GetMessage(System.Globalization.CultureInfo.InvariantCulture),
                           }
                       )
                      .ToArray();

        var fixes = new List<object>();
        var seen = new HashSet<(string, Microsoft.CodeAnalysis.Text.TextSpan)>();
        foreach (var resolved in results.CodeFixResults.Values.SelectMany(static z => z.ResolvedFixes))
        {
            if (!seen.Add((resolved.Diagnostic.Id, resolved.Diagnostic.Location.SourceSpan))) continue;
            foreach (var action in resolved.CodeActions)
            {
                foreach (var operation in await action.CodeAction.GetOperationsAsync(CancellationToken.None))
                {
                    if (operation is not ApplyChangesOperation apply) continue;
                    var text = await apply.ChangedSolution.GetDocument(action.TargetDocument.Id)!.GetTextAsync();
                    fixes.Add(new { Diagnostic = resolved.Diagnostic.Location.GetLineSpan().ToString(), action.CodeAction.Title, Text = text.ToString(), });
                    break;
                }
            }
        }

        return new { Diagnostics = reported, CodeFixes = fixes, };
    }
}
