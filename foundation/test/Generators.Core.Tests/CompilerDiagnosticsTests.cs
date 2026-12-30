using Microsoft.CodeAnalysis;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;

namespace Generators.Core.Tests;

/// <summary>The check every test of a generator runs through: the compiler says nothing the test didn't name (<c>CompilerDiagnostics</c>).</summary>
public class CompilerDiagnosticsTests
{
    [Test]
    [Arguments(FileGenerator.Warning, "CS8603")]
    [Arguments(FileGenerator.Error, "CS0246")]
    public async Task Should_Fail_For_What_The_Compiler_Says_About_A_Generated_File(string written, string id)
    {
        var failure = await Assert.That(() => Generate(written)).Throws<InvalidOperationException>();

        await failure!.Message.Should().Contain(id);
        await failure.Message.Should().Contain("Written.g.cs");
    }

    [Test]
    public async Task Should_Fail_For_What_The_Compiler_Says_About_The_Source()
    {
        var failure = await Assert.That(() => Generate(FileGenerator.Fine, "#nullable enable\npublic class Source { public string Name() => null; }")).Throws<InvalidOperationException>();

        await failure!.Message.Should().Contain("CS8603");
    }

    [Test]
    public async Task Should_Accept_What_The_Test_Names()
    {
        var result = await Generate(FileGenerator.Warning, "", "CS8603");

        await result.FinalDiagnostics.Select(diagnostic => diagnostic.Id).Should().Contain("CS8603");
    }

    // A test that names what is not there would hide the next one.
    [Test]
    public async Task Should_Fail_For_A_Named_Diagnostic_The_Compiler_Does_Not_Report()
    {
        var failure = await Assert.That(() => Generate(FileGenerator.Fine, "", "CS8603")).Throws<InvalidOperationException>();

        await failure!.Message.Should().Contain("CS8603 was expected");
    }

    [Test]
    public async Task Should_Accept_A_Warning_The_Generated_File_Turns_Off() => await Generate("#pragma warning disable CS8603\n" + FileGenerator.Warning);

    private static Task<GeneratorTestResults> Generate(string written, string source = "", params string[] expected) =>
        TestProjectBuilder
           .Create("Application")
           .WithGenerator<FileGenerator>()
           .AddReferences(typeof(object).Assembly)
           .AddSources(source + "\n// " + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(written)))
           .ExpectCompilerDiagnostics(expected)
           .Build()
           .GenerateAsync(TestContext.Current!.Execution.CancellationToken);
}

/// <summary>Writes the file a test asks for in the comment at the end of its source.</summary>
public sealed class FileGenerator : IIncrementalGenerator
{
    /// <summary>A file with nothing to say about.</summary>
    public const string Fine = "public class Written;";

    /// <summary>A file with a nullability warning.</summary>
    public const string Warning = "#nullable enable\npublic class Written { public string Name() => null; }";

    /// <summary>A file that doesn't compile.</summary>
    public const string Error = "public class Written : Missing;";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        context.RegisterSourceOutput(
            context.CompilationProvider,
            static (output, compilation) =>
            {
                var text = compilation.SyntaxTrees.Single().ToString();
                output.AddSource("Written.g.cs", System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(text[( text.LastIndexOf("// ", StringComparison.Ordinal) + 3 )..])));
            }
        );
}
