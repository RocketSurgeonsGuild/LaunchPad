using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Generators.Hosts.Tests.Readers;

/// <summary>Which types a route, query or header value can be read as, and how.</summary>
public class TextValuesTests : ReaderTest
{
    private const string Types = """
        public readonly struct Pair { public static bool TryParse(string text, out Pair pair) { pair = default; return true; } }
        public sealed class Unit { public static bool TryParse(string text, System.IFormatProvider provider, out Unit unit) { unit = new(); return true; } }
        public readonly struct Wrong { public static int TryParse(string text) => 0; public static bool TryParse(int number, out Wrong wrong) { wrong = default; return true; } }
        public readonly struct Bare;
        """;

    private static ITypeSymbol Type(string type) => TypeMember.Of(Operation(HostKind.MinimalApi, $"{Types} public sealed record EditRocket({type} Value) : IRequest<RocketModel>; [Operation<EditRocket>] public static partial class Host;").Request).Single().Type;

    [Test]
    [Arguments("int", true, false)]
    [Arguments("string?", true, false)]
    [Arguments("System.Guid?", true, false)]
    [Arguments("System.DayOfWeek", true, false)]
    [Arguments("System.Version", true, false)]
    [Arguments("Pair", true, false)]
    [Arguments("Unit", true, false)]
    [Arguments("int[]", true, true)]
    [Arguments("Pair?[]", true, true)]
    [Arguments("Wrong", false, false)]
    [Arguments("Bare", false, false)]
    [Arguments("object", false, false)]
    [Arguments("RocketModel[]", false, false)]
    [Arguments("int[][]", false, false)]
    [Arguments("System.Collections.Generic.List<int>", false, false)]
    public async Task Should_Say_What_Can_Be_Read(string type, bool isReadable, bool isCollection) =>
        await TextValues.Read(Type(type), true).Should().BeEqualTo((isReadable, isCollection));

    // A route has each value once.
    [Test]
    public async Task Should_Not_Read_An_Array_From_One_Value() => await TextValues.Read(Type("int[]"), false).Should().BeEqualTo((false, false));

    [Test]
    [Arguments("Pair", ParseKind.TryParse)]
    [Arguments("Unit", ParseKind.TryParseWithProvider)]
    [Arguments("System.Uri", ParseKind.Uri)]
    [Arguments("char", ParseKind.ParsableExplicitly)]
    [Arguments("Wrong", ParseKind.None)]
    [Arguments("RocketModel", ParseKind.None)]
    public async Task Should_Say_How_A_Type_Is_Parsed(string type, object expected) => await TextValues.ParseKindOf(Type(type)).Should().BeEqualTo((ParseKind)expected);

    [Test]
    [Arguments("int?[]", "int", true)]
    [Arguments("int[]", "int", false)]
    [Arguments("System.Guid?", "System.Guid", false)]
    [Arguments("string?[]", "string?", false)]
    public async Task Should_Say_What_One_Value_Is(string type, string element, bool hasNullableItems)
    {
        await TextValues.Element(Type(type)).ToDisplayString().Should().BeEqualTo(element);
        await TextValues.HasNullableItems(Type(type)).Should().BeEqualTo(hasNullableItems);
    }

    // It decides what a diagnostic says: that the type belongs in the body, or that it needs a TryParse.
    [Test]
    [Arguments("RocketModel", true)]
    [Arguments("System.IDisposable", true)]
    [Arguments("int[]", true)]
    [Arguments("Bare", false)]
    [Arguments("string", false)]
    public async Task Should_Tell_An_Object_From_A_Value_Without_A_Parser(string type, bool expected) => await TextValues.IsComplex(Type(type)).Should().BeEqualTo(expected);
}
