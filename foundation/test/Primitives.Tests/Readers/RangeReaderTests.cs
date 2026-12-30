using Microsoft.CodeAnalysis;

using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Primitives.Tests.Readers;

/// <summary>The bounds of a number, date or time, as expressions of its type.</summary>
public class RangeReaderTests : PrimitiveReaderTest
{
    private static RangeRule? Read(string attributes)
    {
        var primitive = Declare($"{attributes} public readonly partial record struct Sample;").Primitive;
        return RangeReader.Read(primitive, PrimitiveValue.Read(primitive)!.Info!, primitive.Rule("PrimitiveRangeAttribute"));
    }

    [Test]
    [Arguments("[NumericPrimitive<int>, PrimitiveRange(1, 10)]", "(int)1", "(int)10")]
    [Arguments("[NumericPrimitive<decimal>, PrimitiveRange(1.5, 10)]", "1.5m", "10m")]
    [Arguments("[NumericPrimitive<float>, PrimitiveRange(-1, 1e40)]", "-1f", null)]
    [Arguments("[NumericPrimitive<double>, PrimitiveRange(-1, 1e40)]", "-1d", "1E+40d")]
    [Arguments("[NumericPrimitive<Half>, PrimitiveRange(-1, 70000)]", "(global::System.Half)(-1)", null)]
    [Arguments("[Latitude]", "-90d", "90d")]
    [Arguments("[Age(Max = 120)]", "(int)0", "(int)120")]
    [Arguments("[Price]", "0m", null)]
    // A rule replaces both bounds of the kind.
    [Arguments("[Age, PrimitiveRange(18, 1e10)]", "(int)18", null)]
    [Arguments("[NumericPrimitive<int>, PrimitiveRange(\"1\", \"5\")]", "int.Parse(\"1\", global::System.Globalization.CultureInfo.InvariantCulture)", "int.Parse(\"5\", global::System.Globalization.CultureInfo.InvariantCulture)")]
    public async Task Should_Write_The_Bounds(string attributes, string? min, string? max)
    {
        var range = await Read(attributes).Should().NotBeNull();

        await range!.Min.Should().BeEqualTo(min);
        await range.Max.Should().BeEqualTo(max);
    }

    [Test]
    public async Task Should_Parse_A_Bound_Of_A_NodaTime_Type_With_Its_Pattern()
    {
        var range = await Read("[DatePrimitive(Kind = DatePrimitiveKind.LocalDate), PrimitiveRange(\"2020-01-01\", \"2030-01-01\")]").Should().NotBeNull();

        await range!.Min!.Should().StartWith("global::NodaTime.Text.LocalDatePattern.");
        await range.Min!.Should().EndWith(".Parse(\"2020-01-01\").Value");
        await range.MaxText.Should().BeEqualTo("2030-01-01");
    }

    [Test]
    [Arguments("[NumericPrimitive<int>]")]
    [Arguments("[StrongId<long>]")]
    [Arguments("[NumericPrimitive<byte>, PrimitiveRange(0, 255)]")]
    [Arguments("[NumericPrimitive<int>, PrimitiveRange(-1e20, 1e20)]")]
    public async Task Should_Read_No_Range_That_Checks_Nothing(string attributes) => await Read(attributes).Should().BeNull();

    [Test]
    [Arguments("[Age]", "RANGE", null)]
    [Arguments("[Age(ErrorMessage = \"old\")]", "RANGE", "old")]
    [Arguments("[Age(ErrorMessage = \"old\"), PrimitiveRange(1, 2, ErrorCode = \"R\")]", "R", null)]
    [Arguments("[Age(ErrorMessage = \"old\"), PrimitiveRange(1, 2)]", "RANGE", null)]
    public async Task Should_Take_The_Error_From_Whatever_Sets_The_Bounds(string attributes, string code, string? message) =>
        await Read(attributes)!.Error.Should().BeEqualTo(new Check(code, message));

    // What is left out of the range decides how a fraction rounds, and whether the limit of the type says something.
    [Test]
    [Arguments(SpecialType.System_Byte, 255, false, false, null)]
    [Arguments(SpecialType.System_Byte, 255, false, true, "(byte)255")]
    [Arguments(SpecialType.System_Byte, 256, false, true, null)]
    [Arguments(SpecialType.System_SByte, -128, true, false, null)]
    [Arguments(SpecialType.System_SByte, -128, true, true, "(sbyte)-128")]
    [Arguments(SpecialType.System_Int32, 1.5, true, false, "(int)2")]
    [Arguments(SpecialType.System_Int32, 1.5, true, true, "(int)1")]
    [Arguments(SpecialType.System_Int32, 1.5, false, false, "(int)1")]
    [Arguments(SpecialType.System_Int32, 1.5, false, true, "(int)2")]
    // The nearest double to the highest long is past it.
    [Arguments(SpecialType.System_Int64, 9223372036854775807d, false, true, null)]
    [Arguments(SpecialType.System_UInt64, 0, true, true, "(ulong)0")]
    [Arguments(SpecialType.System_Decimal, 1e29, false, false, null)]
    [Arguments(SpecialType.System_Double, double.MaxValue, false, false, null)]
    [Arguments(SpecialType.System_Double, double.NaN, false, false, null)]
    [Arguments(SpecialType.System_String, 1, true, false, null)]
    public async Task Should_Write_A_Number_Of_The_Type(SpecialType type, double bound, bool isMin, bool isExclusive, string? expected)
    {
        var value = ValueTypeInfo.From(Declare("[Email] public readonly partial record struct Contact;").Primitive.Compilation.GetSpecialType(type));

        await NumberLiteral.Bound(bound, value, isMin, isExclusive).Should().BeEqualTo(expected);
    }
}
