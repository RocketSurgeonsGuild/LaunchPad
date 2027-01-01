using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Generation;

namespace Generators.Core.Tests;

/// <summary>When a generator reads a declaration again, and when what it read before is still right.</summary>
public class DeclarationCacheTests : TestRecord
{
    private const string Rocket = "public class Rocket { public int Stages() { return 1; } }";
    private const string Pad = "public class Pad { public int Count() { return 1; } }";

    [Test]
    [Arguments(Pad, "public class Pad { public int Count() { return 2; } }")]
    [Arguments(Pad, "// a comment\npublic class Pad { public int Count() { return 1; } }")]
    [Arguments("public class Pad { public int Count => 1; }", "public class Pad { public int Count => 2; }")]
    [Arguments("public class Pad { private readonly int _count = 1; }", "public class Pad { private readonly int _count = 2; }")]
    [Arguments("System.Console.Write(1); public class Pad;", "System.Console.Write(2); System.Console.Write(3); public class Pad;")]
    public async Task Should_Declare_The_Same_After_An_Edit_Of_Code(string before, string after)
    {
        var compilation = Compile(Rocket, before);

        await Declarations.Of(Edit(compilation, 1, after)).Should().BeSameReferenceAs(Declarations.Of(compilation));
    }

    [Test]
    [Arguments(Pad, "public class Pad { public long Count() { return 1; } }")]
    [Arguments(Pad, "public class Pad { public int Count() { return 1; } } public class Tower;")]
    [Arguments(Pad, "[System.Obsolete] public class Pad { public int Count() { return 1; } }")]
    [Arguments("[System.Obsolete(\"a\")] public class Pad;", "[System.Obsolete(\"b\")] public class Pad;")]
    [Arguments("public class Pad { public const int Count = 1; }", "public class Pad { public const int Count = 2; }")]
    [Arguments("public enum Pad { A = 1 }", "public enum Pad { A = 2 }")]
    [Arguments("public class Pad { public void Count(int from = 1) { } }", "public class Pad { public void Count(int from = 2) { } }")]
    [Arguments("public class Pad;", "using System; public class Pad;")]
    [Arguments("public class Pad;", "#nullable enable\npublic class Pad;")]
    [Arguments("public class Pad;", "public class Pad : System.IDisposable;")]
    [Arguments("System.Console.Write(1); public class Pad;", "System.Console.Write(1); public class Tower;")]
    [Arguments("public class Pad;", "System.Console.Write(1); public class Pad;")]
    public async Task Should_Declare_Something_Else_After_An_Edit_Of_A_Declaration(string before, string after)
    {
        var compilation = Compile(Rocket, before);

        await Declarations.Of(Edit(compilation, 1, after)).Should().NotBeSameReferenceAs(Declarations.Of(compilation));
    }

    [Test]
    public async Task Should_Declare_Something_Else_In_Another_Project()
    {
        var compilation = Compile(Rocket, Pad);
        var declarations = Declarations.Of(compilation);

        await Declarations.Of(compilation.Clone()).Should().BeSameReferenceAs(declarations);
        await Declarations.Of(compilation.WithAssemblyName("Other")).Should().NotBeSameReferenceAs(declarations);
        await Declarations.Of(compilation.WithOptions(compilation.Options.WithAllowUnsafe(true))).Should().NotBeSameReferenceAs(declarations);
        await Declarations.Of(compilation.WithReferences(compilation.References.Skip(1))).Should().NotBeSameReferenceAs(declarations);
        await Declarations.Of(compilation.AddSyntaxTrees(Parse("public class Tower;"))).Should().NotBeSameReferenceAs(declarations);
        await Declarations.Of(compilation.RemoveSyntaxTrees(compilation.SyntaxTrees[1])).Should().NotBeSameReferenceAs(declarations);
    }

    [Test]
    public async Task Should_Declare_Something_Else_When_A_Referenced_Project_Is_Another_Version()
    {
        var library = Compile("public class Library;");
        var reference = library.ToMetadataReference();
        var compilation = Compile(Rocket, Pad).AddReferences(reference);
        var declarations = Declarations.Of(compilation);

        await Declarations.Of(compilation.Clone()).Should().BeSameReferenceAs(declarations);
        await Declarations.Of(compilation.ReplaceReference(reference, Edit(library, 0, "public class Other;").ToMetadataReference())).Should().NotBeSameReferenceAs(declarations);
        GC.KeepAlive(reference);
    }

    // A generator sees the project without the generated files and an analyzer with them, and an editor asks for both after each edit.
    [Test]
    public async Task Should_Remember_Two_Versions_That_Are_Asked_For_In_Turn()
    {
        var project = Compile(Rocket, Pad);
        var generated = Parse("public class Generated;");
        var alone = Declarations.Of(project);
        var together = Declarations.Of(project.AddSyntaxTrees(generated));

        for (var i = 2; i < 6; i++)
        {
            project = Edit(project, 1, Pad.Replace("1", i.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal));
            await Declarations.Of(project).Should().BeSameReferenceAs(alone);
            await Declarations.Of(project.AddSyntaxTrees(generated)).Should().BeSameReferenceAs(together);
        }
    }

    [Test]
    public async Task Should_Read_Only_The_Edited_File_Again_After_An_Edit_Of_Code()
    {
        var generator = new Reader();
        var compilation = Compile(Rocket, Pad);
        var driver = CSharpGeneratorDriver.Create(generator).RunGenerators(compilation, TestContext.Current!.Execution.CancellationToken);
        await generator.Taken().Should().BeEquivalentTo(["Rocket", "Pad"]);

        compilation = Edit(compilation, 1, Pad.Replace("1", "2", StringComparison.Ordinal));
        driver = driver.RunGenerators(compilation, TestContext.Current!.Execution.CancellationToken);
        await generator.Taken().Should().BeEquivalentTo(["Pad"]);

        compilation = Edit(compilation, 1, Pad.Replace("Count", "Total", StringComparison.Ordinal));
        driver = driver.RunGenerators(compilation, TestContext.Current!.Execution.CancellationToken);
        await generator.Taken().Should().BeEquivalentTo(["Rocket", "Pad"]);
        await driver.GetRunResult().GeneratedTrees.Length.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Always_Read_A_Type_With_Parts_In_Two_Files_And_What_The_Generator_Does_Not_Keep()
    {
        var generator = new Reader { IsKept = name => name != "Tower" };
        var compilation = Compile(Rocket, Pad, "public partial class Split; public class Tower;", "public partial class Split;");
        var driver = CSharpGeneratorDriver.Create(generator).RunGenerators(compilation, TestContext.Current!.Execution.CancellationToken);
        generator.Taken();

        _ = driver.RunGenerators(Edit(compilation, 1, Pad.Replace("1", "2", StringComparison.Ordinal)), TestContext.Current!.Execution.CancellationToken);

        await generator.Taken().Should().BeEquivalentTo(["Pad", "Split", "Split", "Tower"]);
    }

    [Test]
    public async Task Should_Read_Something_Of_The_Whole_Project_Once_For_The_Same_Declarations()
    {
        var read = 0;
        var ofProject = new ReadOfProject<int>();
        var compilation = Compile(Rocket, Pad);

        await ofProject.Of(compilation, () => ++read).Should().BeEqualTo(1);
        await ofProject.Of(Edit(compilation, 1, Pad.Replace("1", "2", StringComparison.Ordinal)), () => ++read).Should().BeEqualTo(1);
        await ofProject.Of(Edit(compilation, 1, Pad.Replace("Count", "Total", StringComparison.Ordinal)), () => ++read).Should().BeEqualTo(2);
    }

    private static SyntaxTree Parse(string source) => CSharpSyntaxTree.ParseText(source);

    private static CSharpCompilation Compile(params string[] sources) =>
        CSharpCompilation.Create("Sample", sources.Select(Parse), ReferenceAssemblies.Net, new(OutputKind.DynamicallyLinkedLibrary));

    private static CSharpCompilation Edit(CSharpCompilation compilation, int file, string source) => compilation.ReplaceSyntaxTree(compilation.SyntaxTrees[file], Parse(source));

    private sealed class Reader : IIncrementalGenerator
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<string> _read = new();

        public Func<string, bool>? IsKept { get; init; }

        public string[] Taken()
        {
            string[] taken = [.. _read];
            _read.Clear();
            return taken;
        }

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var names = context.SyntaxProvider.CreateDeclarationProvider(
                static (node, _) => node is TypeDeclarationSyntax,
                (syntax, _) =>
                {
                    var name = ( (TypeDeclarationSyntax)syntax.Node ).Identifier.ValueText;
                    _read.Enqueue(name);
                    return name;
                },
                IsKept
            );
            context.RegisterSourceOutput(names.Collect().SelectMany(static (all, _) => all.Distinct()), static (output, name) => output.AddSource(name + ".g.cs", "// " + name));
        }
    }
}
