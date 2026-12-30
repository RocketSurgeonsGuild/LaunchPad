using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers;

namespace Analyzers.Tests;

/// <summary>
///     What a generator looks for is a symbol, so it doesn't matter how the source names it: by a simple name, with its namespace, or through
///     an alias. The compilations have no implicit usings, so what is written may not count on a name the source didn't import.
/// </summary>
public class SpellingTests
{
    private const string FoundationNamespace = "Rocket.Surgery.LaunchPad.Foundation";
    private const string HotChocolateNamespace = "Rocket.Surgery.LaunchPad.HotChocolate";

    public static IEnumerable<Func<(string Usings, string BaseList)>> PropertyTracking()
    {
        foreach (var spelling in Spellings(FoundationNamespace, "IPropertyTracking", "Request")) yield return spelling;

        // the interface without a type argument that IPropertyTracking<T> extends
        yield return () => ($"using {FoundationNamespace};", "IPropertyTracking, IPropertyTracking<Request>");
    }

    public static IEnumerable<Func<(string Usings, string BaseList)>> OptionalTracking() =>
        Spellings(HotChocolateNamespace, "IOptionalTracking", "PatchRocket");

    private static IEnumerable<Func<(string Usings, string BaseList)>> Spellings(string ns, string name, string argument)
    {
        yield return () => ($"using {ns};", $"{name}<{argument}>");
        yield return () => ("", $"global::{ns}.{name}<{argument}>");
        yield return () => ("", $"{ns}.{name}<{argument}>");
        yield return () => ($"using LaunchPad = {ns};", $"LaunchPad.{name}<{argument}>");
        yield return () => ($"using LaunchPad = {ns};", $"LaunchPad::{name}<{argument}>");
        yield return () => ($"using Tracks = {ns}.{name}<Sample.{argument}>;", "Tracks");
        // another interface whose name starts the same way
        yield return () => ($"using {ns};", $"{name}Notes, {name}<{argument}>");
    }

    [Test]
    [MethodDataSource(nameof(PropertyTracking))]
    public async Task Should_Track_Properties_However_The_Interface_Is_Written(string usings, string baseList)
    {
        var (result, errors) = Run(
            [new PropertyTrackingGenerator()],
            $$"""
              {{usings}}
              namespace Sample;

              public interface IPropertyTrackingNotes;
              // NotFound is in the namespace some of the spellings make an alias of, which doesn't import it.
              public record Request(string SerialNumber, global::{{FoundationNamespace}}.NotFound? Missing);
              public partial record PatchRocket : {{baseList}};
              // Another part with a base list of its own: the members are written once.
              public partial record PatchRocket : System.IDisposable
              {
                  public void Dispose() { }
              }
              """
        );

        await result.Diagnostics.Should().BeEmpty();
        await errors.Should().BeEmpty();
        await result.GeneratedTrees.Length.Should().BeEqualTo(1);
        await result.GeneratedTrees[0].ToString().Should().Contain("Assigned<string> SerialNumber");
    }

    [Test]
    [MethodDataSource(nameof(OptionalTracking))]
    public async Task Should_Write_Optionals_However_The_Interface_Is_Written(string usings, string baseList)
    {
        var (result, errors) = Run(
            [new PropertyTrackingGenerator(), new GraphqlOptionalPropertyTrackingGenerator()],
            $$"""
              {{usings}}
              namespace Sample;

              public interface IPropertyTrackingNotes;
              public interface IOptionalTrackingNotes;
              public record Request(string SerialNumber);
              public partial record PatchRocket : IPropertyTrackingNotes, global::{{FoundationNamespace}}.IPropertyTracking<Request>;
              public partial record PatchGraphRocket : {{baseList}};
              // Another part with a base list of its own: the members are written once.
              public partial record PatchGraphRocket : System.IDisposable
              {
                  public void Dispose() { }
              }
              """
        );

        await result.Diagnostics.Should().BeEmpty();
        await errors.Should().BeEmpty();
        await result.GeneratedTrees.Length.Should().BeEqualTo(2);
        await result.GeneratedTrees[1].ToString().Should().Contain("Optional<string?> SerialNumber");
    }

    [Test]
    [Arguments("", $"global::{FoundationNamespace}.InheritFrom<Request>")]
    [Arguments($"using LaunchPad = {FoundationNamespace};", "LaunchPad::InheritFrom(typeof(Request))")]
    [Arguments($"using Copies = {FoundationNamespace}.InheritFromAttribute<Sample.Request>;", "Copies")]
    [Arguments($"using Copies = {FoundationNamespace}.InheritFromAttribute;", "Copies(typeof(Request))")]
    [Arguments("", $"global::{FoundationNamespace}.Mutable<Request>")]
    [Arguments($"using LaunchPad = {FoundationNamespace};", "LaunchPad::Mutable(typeof(Request))")]
    [Arguments($"using View = {FoundationNamespace}.MutableAttribute<Sample.Request>;", "View")]
    [Arguments($"using View = {FoundationNamespace}.MutableAttribute;", "View(typeof(Request))")]
    public async Task Should_Copy_Members_However_The_Attribute_Is_Written(string usings, string attribute)
    {
        var (result, errors) = Run(
            [new InheritFromGenerator(), new MutableGenerator()],
            $$"""
              {{usings}}
              namespace Sample;

              public class Request { public string SerialNumber { get; set; } = ""; }

              [{{attribute}}]
              public partial class Copy;
              """
        );

        await result.Diagnostics.Should().BeEmpty();
        await errors.Should().BeEmpty();
        await result.GeneratedTrees.Length.Should().BeEqualTo(1);
    }

    private static (GeneratorDriverRunResult Result, string[] Errors) Run(IIncrementalGenerator[] generators, string source)
    {
        var tree = GeneratorBenchmarkTests.Parse("Input.cs", source);
        var compilation = CSharpCompilation.Create(
            "Spelling",
            [tree],
            GeneratorBenchmarkTests.References(),
            new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
        );
        var driver = CSharpGeneratorDriver
                    .Create(generators.Select(z => z.AsSourceGenerator()), parseOptions: (CSharpParseOptions)tree.Options)
                    .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out _);
        return (driver.GetRunResult(), [.. updated.GetDiagnostics().Where(z => z.Severity == DiagnosticSeverity.Error).Select(z => z.ToString())]);
    }
}
