using Microsoft.CodeAnalysis;

using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Primitives.Tests.Readers;

/// <summary>The members of a smart enum and what each carries.</summary>
public class SmartEnumReaderTests : PrimitiveReaderTest
{
    private static (string Members, string Data, string[] Messages) Read(bool isClass, string body, string value = "int")
    {
        var declared = Declare($"[SmartEnum<{value}>] public {( isClass ? "closed partial class" : "readonly partial record struct" )} Size {{ {body} private class Hidden; public class Seen; }}");
        var read = new SmartEnumReader(declared.Primitive, PrimitiveValue.Read(declared.Primitive)!.Type!, CancellationToken.None).Read();
        return read is var (members, data)
            ? (string.Join(' ', members.Select(static z => z.Name + ":" + z.Class)), string.Join(' ', data.Select(static z => z.Name + ":" + z.Type)), declared.Messages)
            : ("none", "none", declared.Messages);
    }

    [Test]
    [Arguments(true, "public static readonly Size Small = new Small_(1); public static Size Large { get; } = new Size.Large_(value: 2);", "Small:Small_ Large:Large_")]
    [Arguments(false, "public static readonly Size Small = new(1); public static Size Large { get; } = new Size(2);", "Small: Large:")]
    // Neither is a member: one is computed, the other of another type.
    [Arguments(false, "public static readonly Size Small = new(1); public static Size Default => Small; public static readonly int Count = 1;", "Small:")]
    [Arguments(false, "", "")]
    public async Task Should_Read_The_Members(bool isClass, string body, string expected)
    {
        var (members, _, messages) = Read(isClass, body);

        await messages.Should().BeEmpty();
        await members.Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments("public string? Label { get; }", "Label:string?")]
    [Arguments("private readonly int _rank;", "_rank:int")]
    [Arguments("public Seen Part { get; }", "Part:global::Sample.Size.Seen")]
    // It has a value of its own, or none.
    [Arguments("public string Label { get; } = \"a\";", "")]
    [Arguments("public string Label => \"a\";", "")]
    [Arguments("public string Label { get; set; }", "")]
    [Arguments("public virtual string Label { get; }", "")]
    [Arguments("private readonly int _rank = 1;", "")]
    [Arguments("private int _rank;", "")]
    [Arguments("public const int Rank = 1;", "")]
    public async Task Should_Read_What_A_Member_Carries(string body, string expected)
    {
        var (_, data, messages) = Read(true, body);

        await messages.Should().BeEmpty();
        await data.Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments(true, "public static readonly Size Small = new(1);", "LPAD2104")]
    [Arguments(true, "public static readonly Size Small = new Large_(1);", "LPAD2104")]
    [Arguments(true, "static readonly Size Small = new Small_(1);", "LPAD2103")]
    [Arguments(true, "public static Size Small = new Small_(1);", "LPAD2103")]
    [Arguments(true, "public static Size Small { get; set; } = new Small_(1);", "LPAD2103")]
    [Arguments(true, "public static readonly Size All = new All_(1);", "LPAD2103")]
    [Arguments(true, "public int Value { get; }", "LPAD2103")]
    // Every member's class takes it, and is internal.
    [Arguments(true, "private Hidden Part { get; }", "LPAD2103")]
    [Arguments(true, "private Hidden[] Parts { get; }", "LPAD2103")]
    [Arguments(false, "public static readonly Size Small = new();", "LPAD2103")]
    [Arguments(false, "public static readonly Size Small = new(1); public static readonly Size Alias = Small;", "LPAD2103")]
    [Arguments(true, "public static readonly Size Small = new Small_(1); public static readonly Size Large = new Large_(name: \"a\", value: 1);", "LPAD2105")]
    // Each mistake is reported, not only the first.
    [Arguments(true, "public static readonly Size Small = new(1); public int Name { get; }", "LPAD2104 LPAD2103")]
    public async Task Should_Report_What_Is_No_Member(bool isClass, string body, string expected)
    {
        var (members, _, messages) = Read(isClass, body);

        await members.Should().BeEqualTo("none");
        await string.Join(' ', messages.Select(static z => z[..8])).Should().BeEqualTo(expected);
    }

    // As the value the member has, whatever the constant was written as; what isn't constant can't be compared.
    [Test]
    [Arguments("long", "1", "1L", true)]
    [Arguments("double", "'a'", "97", true)]
    [Arguments("DayOfWeek", "DayOfWeek.Sunday", "(DayOfWeek)0", true)]
    [Arguments("string", "\"a\"", "\"A\"", false)]
    [Arguments("int", "1", "int.Parse(\"1\")", false)]
    [Arguments("byte", "300", "300", false)]
    public async Task Should_Compare_The_Values(string type, string first, string second, bool isShared)
    {
        var (_, _, messages) = Read(false, $"public static readonly Size Small = new({first}); public static readonly Size Large = new({second});", type);

        await messages.Should().HaveCount(isShared ? 1 : 0);
        if (isShared) await messages.Single().Should().StartWith("LPAD2105");
    }

    // Hidden is seen by all of Holder. A smart enum in a private type of Holder isn't seen further than that, one beside Hidden is.
    [Test]
    [Arguments("public partial class Holder { private class Hidden; [SmartEnum<int>] public closed partial class Size { private Hidden Part { get; } } }", true)]
    [Arguments("public partial class Holder { private class Hidden; private partial class Inner { [SmartEnum<int>] public closed partial class Size { private Hidden Part { get; } } } }", false)]
    [Arguments("public partial class Holder { private class Hidden; [SmartEnum<int>] private closed partial class Size { private Hidden Part { get; } } }", false)]
    [Arguments("public partial class Holder { private class Hidden; [SmartEnum<int>] public closed partial class Size { private System.Collections.Generic.List<Hidden> Part { get; } } }", true)]
    public async Task Should_Say_Where_A_Type_Can_Not_Be_Seen(string source, bool expected)
    {
        var type = Declare(source).Primitive.Type;

        await SmartEnumDataReader.LessAccessibleThanInternal(type.GetMembers("Part").OfType<IPropertySymbol>().Single().Type, type).Should().BeEqualTo(expected);
    }
}
