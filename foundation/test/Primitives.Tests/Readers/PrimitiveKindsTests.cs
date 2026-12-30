using Microsoft.CodeAnalysis;

using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Primitives.Tests.Readers;

/// <summary>What the kinds are, for every primitive attribute there is.</summary>
public class PrimitiveKindsTests : PrimitiveReaderTest
{
    // An attribute without a shape is a kind the generator leaves alone without a word.
    [Test]
    public async Task Should_Know_The_Shape_Of_Every_Primitive_Attribute()
    {
        var compilation = Declare("[Email] public readonly partial record struct Contact;").Primitive.Compilation;
        string[] kinds = [
            .. compilation
              .Assembly.GlobalNamespace.GetNamespaceMembers()
              .SelectMany(static z => AllTypes(z))
              .Where(static z => !z.IsAbstract && PrimitiveReader.IsPrimitiveAttribute(z) && z.Name != "TypedPrimitiveAttribute")
              .Select(static z => PrimitiveReader.KindOf(z)),
        ];

        await kinds.Should().HaveCount(45);
        await kinds.Where(static z => PrimitiveKinds.ShapeOf(z) is null).Should().BeEmpty();
        await PrimitiveKinds.ShapeOf("Trim").Should().BeNull();
    }

    private static IEnumerable<INamedTypeSymbol> AllTypes(INamespaceSymbol space) => space.GetTypeMembers().Concat(space.GetNamespaceMembers().SelectMany(AllTypes));

    [Test]
    [Arguments("Price", "decimal")]
    [Arguments("Age", "int")]
    [Arguments("Latitude", "double")]
    public async Task Should_Say_What_Number_A_Kind_Is(string kind, string expected) =>
        await PrimitiveKinds.NumericKindValue(kind, Declare("[Email] public readonly partial record struct Contact;").Primitive.Compilation).ToDisplayString().Should().BeEqualTo(expected);

    // The names are looked up in System and NodaTime, so one that isn't a type there would refuse every use of it.
    [Test]
    public async Task Should_Find_The_Type_Of_Every_Date_Kind()
    {
        var compilation = Declare("[Email] public readonly partial record struct Contact;").Primitive.Compilation;
        var kinds = compilation.GetTypeByMetadataName("Rocket.Surgery.LaunchPad.Primitives.DatePrimitiveKind")!.GetMembers().OfType<IFieldSymbol>().Where(static z => z.HasConstantValue).ToArray();

        await kinds.Should().HaveCount(14);
        await kinds.Where(z => PrimitiveKinds.DateKindValue((int)z.ConstantValue!, compilation)?.Name != z.Name).Select(static z => z.Name).Should().BeEmpty();
        await PrimitiveKinds.DateKindName(55).Should().BeEqualTo("55");
    }
}
