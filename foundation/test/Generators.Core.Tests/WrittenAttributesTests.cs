using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Generation;

namespace Generators.Core.Tests;

/// <summary>A wrong no would leave something out without a word, so every way to write an attribute is here.</summary>
public class WrittenAttributesTests : TestRecord
{
    private const string Attributes = "namespace Library { public class MarkAttribute : System.Attribute; public class MarkAttribute<T> : System.Attribute; public class Plain : System.Attribute; }";

    [Test]
    [Arguments("using Library; [Mark] class Target;", "")]
    [Arguments("using Library; [MarkAttribute] class Target;", "")]
    [Arguments("using Library; [System.Obsolete, @MarkAttribute()] class Target;", "")]
    [Arguments("[Library.Mark] class Target;", "")]
    [Arguments("[global::Library.MarkAttribute] class Target;", "")]
    [Arguments("using Library; [Mark<int>] class Target;", "")]
    [Arguments("[Library.Mark<int>] class Target;", "")]
    [Arguments("using L = Library; [L::Mark] class Target;", "")]
    [Arguments("using Other = Library.MarkAttribute; [Other] class Target;", "")]
    [Arguments("using OtherAttribute = Library.MarkAttribute; [Other] class Target;", "")]
    [Arguments("using Other = Library.MarkAttribute<int>; [Other] class Target;", "")]
    [Arguments("namespace N { using Other = Library.MarkAttribute; [Other] class Target; }", "")]
    [Arguments("using Inner = Library.MarkAttribute; namespace N { using Other = Inner; [Other] class Target; }", "")]
    [Arguments("[Other] class Target;", "global using Other = Library.MarkAttribute;")]
    [Arguments("partial class Target;", "using Library; [Mark] partial class Target;")]
    public async Task Should_Find_An_Attribute_However_It_Is_Written(string source, string other)
    {
        var target = Compile(source, other).GetSymbolsWithName("Target").Single();

        // the compiler sees it too, or the case is about nothing
        await target.GetAttributes().Any(static z => z.AttributeClass?.Name == "MarkAttribute").Should().BeTrue();
        await target.MayHave("Mark").Should().BeTrue();
        await target.MayHave("Other", "Mark").Should().BeTrue();
        await target.MayHave(static name => name == "Mark").Should().BeTrue();
    }

    [Test]
    [Arguments("class Target;", "")]
    [Arguments("[System.Obsolete] class Target;", "")]
    [Arguments("class Target { [Library.Mark] int Member; }", "")]
    [Arguments("[NotNull] class Target;", "global using NotNullAttribute = System.ObsoleteAttribute;")]
    [Arguments("[System.Obsolete] class Target;", "global using Other = Library.MarkAttribute;")]
    public async Task Should_Say_No_Without_The_Attribute(string source, string other) =>
        await Compile(source, other).GetSymbolsWithName("Target").Single().MayHave("Mark").Should().BeFalse();

    [Test]
    [Arguments("class C { [Library.Mark] int Target; }", true)]
    [Arguments("class C { [Library.Mark] int A, Target; }", true)]
    [Arguments("class C { [System.Obsolete] int Target; }", false)]
    [Arguments("class C { [Library.Mark] int Target { get; } }", true)]
    [Arguments("class C { [Library.Mark] void Target() { } }", true)]
    [Arguments("enum C { [Library.Mark] Target }", true)]
    [Arguments("enum C { Target }", false)]
    // the property of a record's parameter is declared by the parameter
    [Arguments("record C([property: Library.Mark] int Target);", true)]
    [Arguments("record C(int Target);", false)]
    // either part of a partial member gives both its attributes
    [Arguments("partial class C { [Library.Mark] public partial int Target { get; } public partial int Target => 1; }", true)]
    [Arguments("partial class C { public partial int Target { get; } [Library.Mark] public partial int Target => 1; }", true)]
    public async Task Should_Know_A_Member(string source, bool expected)
    {
        foreach (var member in Compile(source).GetTypeByMetadataName("C")!.GetMembers("Target")) await member.MayHave("Mark").Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments("class C { void M([Library.Mark] int target) { } }", true)]
    [Arguments("class C { void M(int target) { } }", false)]
    public async Task Should_Know_A_Parameter(string source, bool expected)
    {
        var method = (IMethodSymbol)Compile(source).GetTypeByMetadataName("C")!.GetMembers("M").Single();

        await method.Parameters[0].MayHave("Mark").Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Not_Know_What_Has_No_Declaration()
    {
        var compilation = Compile("record C;");

        await compilation.GetSpecialType(SpecialType.System_String).MayHave("Mark").Should().BeTrue();
        await compilation.GetTypeByMetadataName("C")!.GetMembers("EqualityContract").Single().MayHave("Mark").Should().BeTrue();
    }

    private static CSharpCompilation Compile(params string[] sources) =>
        CSharpCompilation.Create("Sample", sources.Append(Attributes).Select(static z => CSharpSyntaxTree.ParseText(z)), ReferenceAssemblies.Net, new(OutputKind.DynamicallyLinkedLibrary));
}
