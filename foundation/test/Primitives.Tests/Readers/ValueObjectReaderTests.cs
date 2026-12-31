using Rocket.Surgery.LaunchPad.Generation;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Primitives.Tests.Readers;

/// <summary>The values a value object holds.</summary>
public class ValueObjectReaderTests : PrimitiveReaderTest
{
    private static (EquatableArray<MemberInfo>? Members, string[] Messages) Read(string source, bool nodaTime = true)
    {
        var declared = Declare(source, nodaTime);
        return (ValueObjectReader.Read(declared.Primitive), declared.Messages);
    }

    [Test]
    [Arguments("[Money]", "Amount:decimal Currency:string")]
    [Arguments("[DateRange]", "Start:global::System.DateOnly End:global::System.DateOnly")]
    [Arguments("[TimeRange]", "Start:global::System.TimeOnly End:global::System.TimeOnly")]
    [Arguments("[DateRange(Kind = DatePrimitiveKind.LocalDate)]", "Start:global::NodaTime.LocalDate End:global::NodaTime.LocalDate")]
    public async Task Should_Have_The_Values_Of_A_Kind(string attribute, string expected)
    {
        var (members, messages) = Read($"{attribute} public readonly partial record struct Sample;");

        await messages.Should().BeEmpty();
        await string.Join(' ', members!.Value.Select(static z => z.Name + ":" + z.Type)).Should().BeEqualTo(expected);
    }

    // What can be set, and nothing the generator couldn't give back.
    [Test]
    public async Task Should_Read_The_Properties_An_Application_Declares()
    {
        var (members, _) = Read(
            """
            [ValueObject] public readonly partial record struct Sample { public string? Name { get; init; } public Contact? Contact { get; init; } public Size Size { get; init; } public int Computed => 1; public static string Shared { get; set; } public Version Version { get; init; } }
            [Email] public readonly partial record struct Contact;
            [SmartEnum<int>] public readonly partial record struct Size;
            """
        );

        var read = members!.Value.ToDictionary(static z => z.Name);
        await string.Join(' ', read.Keys).Should().BeEqualTo("Name Contact Size Version");
        await read["Name"].IsNullable.Should().BeTrue();
        await read["Contact"].IsNullableValueType.Should().BeTrue();
        await read["Contact"].PrimitiveValue!.IsString.Should().BeTrue();
        await read["Size"].IsSmartEnum.Should().BeTrue();
        await read["Contact"].IsSmartEnum.Should().BeFalse();
        await read["Version"].Value.Should().BeNull();
    }

    [Test]
    [Arguments("[ValueObject] public readonly partial record struct Sample;", "a [ValueObject] holds at least one value")]
    [Arguments("[ValueObject] public readonly partial record struct Sample { public int Count { get; } }", "a [ValueObject] holds at least one value")]
    [Arguments("[DateRange(Kind = DatePrimitiveKind.TimeOnly)] public readonly partial record struct Sample;", "[DateRange]'s Kind is DateOnly or LocalDate")]
    [Arguments("[TimeRange(Kind = DatePrimitiveKind.DateOnly)] public readonly partial record struct Sample;", "[TimeRange]'s Kind is TimeOnly or LocalTime")]
    [Arguments("[Money] public readonly partial record struct Amount;", "a [Money] can't be named Amount, the name of one of its values")]
    public async Task Should_Report_A_Value_Object_Without_Values(string source, string expected)
    {
        var (members, messages) = Read(source);

        await members.Should().BeNull();
        await messages.Single().Should().StartWith("LPAD2103: ");
        await messages.Single().Should().Contain(expected);
    }
}
