namespace Primitives.Tests.Generator;

/// <summary>
///     Numeric domain primitives: <c>[NumericPrimitive&lt;T&gt;]</c> with its operators and range, and the numeric kinds.
/// </summary>
public class NumericPrimitiveGeneratorTests
{
    [Test]
    public async Task Should_Complete_A_Numeric_Primitive_With_Operators()
    {
        var result = await GeneratorTestBuilder.Generate(
            """
            using Rocket.Surgery.LaunchPad.Primitives;

            namespace Sample;

            [NumericPrimitive<int>(Operations = NumericOperations.All), PrimitiveRange(0, 100)]
            public readonly partial record struct Score;

            [NumericPrimitive<double>(Operations = NumericOperations.Addition | NumericOperations.ScalarDivision), PrimitiveRange(0, 1000, MaxExclusive = true, ErrorCode = "TOO_FAR")]
            public sealed partial record Distance;
            """
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Complete_A_Numeric_Primitive_Without_Rules()
    {
        // No range: a long checks nothing; a decimal only its kind's rules.
        var result = await GeneratorTestBuilder.Generate(
            """
            using Rocket.Surgery.LaunchPad.Primitives;

            namespace Sample;

            [NumericPrimitive<long>]
            public readonly partial record struct Counter;

            [NumericPrimitive<decimal>(Operations = NumericOperations.Negation)]
            public sealed partial record Balance;
            """
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    // C# reads (global::System.Half)-1 as a subtraction, as Half and the 128 bit numbers have no keyword.
    [Test]
    [Arguments("System.Half", "-1.5, -0.5", "((global::System.Half)(-1.5))", "((global::System.Half)(-0.5))")]
    [Arguments("System.Int128", "-20, -10", "((global::System.Int128)(-20))", "((global::System.Int128)(-10))")]
    [Arguments("System.UInt128", "-5, 10", null, "((global::System.UInt128)10)")]
    [Arguments("sbyte", "-20, -10", "((sbyte)-20)", "((sbyte)-10)")]
    public async Task Should_Write_A_Negative_Bound(string type, string bounds, string? minimum, string maximum)
    {
        var result = await GeneratorTestBuilder.Generate($"using Rocket.Surgery.LaunchPad.Primitives; namespace Sample; [NumericPrimitive<{type}>, PrimitiveRange({bounds})] public readonly partial record struct Reading;");

        await result.ShouldCompileCleanly();
        var written = string.Join("\n", result.Results.Values.SelectMany(z => z.SyntaxTrees).Select(z => z.ToString()));
        await written.Should().Contain(maximum);
        if (minimum is { }) await written.Should().Contain(minimum);
        else await written.Should().NotContain("must be at least");
    }

    [Test]
    public async Task Should_Complete_The_Numeric_Kinds()
    {
        var result = await GeneratorTestBuilder.Generate(
            """
            using Rocket.Surgery.LaunchPad.Primitives;

            namespace Sample;

            [Percentage]
            public readonly partial record struct Completion;

            [Latitude]
            public sealed partial record Latitude;

            [Rating(Max = 10, Scale = 2)]
            public readonly partial record struct Stars;

            [Week(IsoWeekNumbering = false)]
            public sealed partial record WeekOfYear;

            [Age(Max = 120, ErrorMessage = "Not a human age.")]
            public readonly partial record struct PersonAge;
            """
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }
}
