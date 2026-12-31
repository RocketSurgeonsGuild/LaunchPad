using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Rocket.Surgery.LaunchPad.Generation;

namespace Generators.Core.Tests;

/// <summary>What every generator and analyzer reads and writes with (<c>foundation/src/Shared/Generation</c>), each on its own.</summary>
public class SharedReaderTests : TestRecord
{
    [Test]
    [Arguments("public static partial class Launches { public partial class Target; }", "static partial class Launches")]
    [Arguments("public partial struct Launches { public partial class Target; }", "partial struct Launches")]
    [Arguments("public readonly partial record struct Launches { public partial class Target; }", "partial record struct Launches")]
    [Arguments("internal abstract partial record Launches { public partial class Target; }", "partial record Launches")]
    [Arguments("public partial interface Launches { public partial class Target; }", "partial interface Launches")]
    [Arguments("public partial class Launches<T, @class> where T : class { public partial class Target; }", "partial class Launches<T, @class>")]
    // it counts for the part it is on only, so a part that names a pointer needs it too
    [Arguments("public static unsafe partial class Launches { public partial class Target; }", "static unsafe partial class Launches")]
    [Arguments("public partial class @struct { public partial class Target; }", "partial class @struct")]
    [Arguments("public partial class @required { public partial class Target; }", "partial class @required")]
    public async Task Should_Declare_A_Containing_Type_As_What_It_Is(string source, string expected)
    {
        var target = Target(source);

        await string.Join(" / ", ContainingTypes.Declarations(target)).Should().BeEqualTo(expected);
        // what is written is a part of the type, not another type or an error
        var closing = new string('}', ContainingTypes.Declarations(target).Length);
        await Compile(source, string.Concat(ContainingTypes.Declarations(target).Select(z => z + " { ")) + ContainingTypes.Declaration(target) + " { public int Added; } " + closing)
             .GetDiagnostics()
             .Where(z => z.Severity == DiagnosticSeverity.Error)
             .Should()
             .BeEmpty();
    }

    [Test]
    public async Task Should_Declare_The_Outermost_Type_First()
    {
        var target = Target("public partial class Outer<T> { public partial struct Middle { public partial record Target<TItem>; } }");

        await string.Join(" / ", ContainingTypes.Declarations(target)).Should().BeEqualTo("partial class Outer<T> / partial struct Middle");
        await ContainingTypes.Declaration(target).Should().BeEqualTo("partial record Target<TItem>");
        await ContainingTypes.SelfReference(target).Should().BeEqualTo("Target<TItem>");
        await string.Join(" / ", ContainingTypes.SelfAndAround(target).Select(z => z.Name)).Should().BeEqualTo("Target / Middle / Outer");
        await string.Join(" / ", ContainingTypes.Around(target).Select(z => z.Name)).Should().BeEqualTo("Middle / Outer");
    }

    [Test]
    public async Task Should_Name_The_Types_That_Are_Not_Partial_Innermost_First()
    {
        await string.Join(" / ", ContainingTypes.NotPartial(Target("public class Outer { public partial class Middle { public class Target; } }")).Select(z => z.Name))
                    .Should()
                    .BeEqualTo("Target / Outer");
        // one part says it: the compiler reports the other
        await ContainingTypes.NotPartial(Target("public partial class Target; public class Target { }")).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Read_Every_Type_Of_An_Assembly_Once_And_A_Nested_One_After_The_Type_Around_It()
    {
        var compilation = Compile("class A { class B<T> { struct C; } } namespace N { interface D; namespace M { enum E { One } } delegate void F(); }");
        var types = AssemblyTypes.Of(compilation.Assembly, CancellationToken.None).Select(z => z.Name).ToArray();

        await string.Join(" ", types.Order(StringComparer.Ordinal)).Should().BeEqualTo("A B C D E F");
        await string.Join(" ", types.Where(z => z is "A" or "B" or "C")).Should().BeEqualTo("A B C");
    }

    [Test]
    public async Task Should_Know_What_An_Assembly_References()
    {
        var assembly = Compile("class A;").AddReferences(ReferenceAssemblies.Of(typeof(Keryx.IRequest).Assembly.Location)).Assembly;

        await assembly.References(typeof(Keryx.IRequest).Assembly.GetName().Name!).Should().BeTrue();
        await assembly.References("Keryx.Missing").Should().BeFalse();
    }

    [Test]
    public async Task Should_Keep_Where_A_Diagnostic_Is_Without_The_Syntax_Tree()
    {
        var descriptor = new DiagnosticDescriptor("TEST0001", "Title", "Type {0} is wrong", "Test", DiagnosticSeverity.Warning, true);
        var location = CSharpSyntaxTree.ParseText("class A;\nclass B;", path: "Types.cs").GetRoot().DescendantNodes().Last().GetLocation();
        var info = DiagnosticInfo.Create(descriptor, LocationInfo.From(location), "B");
        var diagnostic = info.ToDiagnostic();

        await diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().BeEqualTo("Type B is wrong");
        await diagnostic.Location.GetLineSpan().Should().BeEqualTo(location.GetLineSpan());
        await diagnostic.Location.SourceTree.Should().BeNull();
        await info.Should().BeEqualTo(DiagnosticInfo.Create(descriptor, LocationInfo.From(location), "B"));
    }

    [Test]
    public async Task Should_Name_A_Type_As_Metadata_Does()
    {
        await Target("namespace @event.Sample; public class Outer<T> { public class Target<TItem>; }").MetadataName().Should().BeEqualTo("event.Sample.Outer`1+Target`1");
        await Target("public class Target;").MetadataName().Should().BeEqualTo("Target");
    }

    [Test]
    [Arguments("URL", "uRL", "url")]
    [Arguments("UrlPath", "urlPath", "urlPath")]
    [Arguments("IOStream", "iOStream", "ioStream")]
    [Arguments("ID", "iD", "id")]
    [Arguments("Name", "name", "name")]
    [Arguments("name", "name", "name")]
    [Arguments("", "", "")]
    public async Task Should_Write_A_Name_In_Camel_Case(string name, string camelCase, string json)
    {
        await Identifiers.CamelCase(name).Should().BeEqualTo(camelCase);
        await Identifiers.JsonCamelCase(name).Should().BeEqualTo(json);
        await System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(name).Should().BeEqualTo(json);
    }

    [Test]
    public async Task Should_Write_Lines_At_Their_Indentation()
    {
        var writer = new SourceWriter("\r\n");
        writer.Open("class A").Line("// one\n// two").Line().Open("void B()").Line("C();").Close().Open("D E => new()").Line("F = 1,").Close(";").Close();

        await writer.ToString()
                    .Should()
                    .BeEqualTo(
                         "class A\n{\n    // one\n    // two\n\n    void B()\n    {\n        C();\n    }\n    D E => new()\n    {\n        F = 1,\n    };\n}\n".Replace("\n", "\r\n", StringComparison.Ordinal)
                     );
    }

    [Test]
    public async Task Should_Compare_Arrays_By_Their_Items()
    {
        EquatableArray<string> one = new(["a", "b"]);
        EquatableArray<string> same = new(["a", "b"]);

        await ( one == same ).Should().BeTrue();
        await one.GetHashCode().Should().BeEqualTo(same.GetHashCode());
        await ( one == new EquatableArray<string>(["b", "a"]) ).Should().BeFalse();
        // a model that was never given the array has the default one, which is empty too
        await default(EquatableArray<string>).Equals(EquatableArray<string>.Empty).Should().BeTrue();
        await default(EquatableArray<string>).Length.Should().BeEqualTo(0);
    }

    private static CSharpCompilation Compile(params string[] sources) =>
        CSharpCompilation.Create(
            "Sample",
            sources.Select(static z => CSharpSyntaxTree.ParseText(z)),
            ReferenceAssemblies.Net,
            new(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true)
        );

    private static INamedTypeSymbol Target(string source) => AssemblyTypes.Of(Compile(source).Assembly, CancellationToken.None).Single(static z => z.Name == "Target");
}
