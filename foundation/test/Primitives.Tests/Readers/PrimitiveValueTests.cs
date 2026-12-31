using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Primitives.Tests.Readers;

/// <summary>The value of a domain primitive, and the ones it can't have.</summary>
public class PrimitiveValueTests : PrimitiveReaderTest
{
    [Test]
    [Arguments("[Email]", "string", "email")]
    [Arguments("[Url]", "string", "uri")]
    [Arguments("[StringPrimitive]", "string", null)]
    [Arguments("[NumericPrimitive<short>]", "short", null)]
    [Arguments("[Price]", "decimal", null)]
    [Arguments("[StrongId<Guid>]", "System.Guid", "uuid")]
    [Arguments("[StrongId<string>]", "string", null)]
    // Of a type no generated code parses, which its members give as it is.
    [Arguments("[SmartEnum<DayOfWeek>]", "System.DayOfWeek", null)]
    [Arguments("[DatePrimitive]", "System.DateOnly", null)]
    [Arguments("[DatePrimitive(Kind = DatePrimitiveKind.Instant)]", "NodaTime.Instant", "date-time")]
    [Arguments("[DatePrimitive(Kind = DatePrimitiveKind.LocalTime)]", "NodaTime.LocalTime", "time")]
    [Arguments("[DatePrimitive(Kind = DatePrimitiveKind.Period)]", "NodaTime.Period", "duration")]
    [Arguments("[DatePrimitive(Kind = DatePrimitiveKind.YearMonth)]", "NodaTime.YearMonth", null)]
    [Arguments("[BirthDate(Kind = DatePrimitiveKind.LocalDate)]", "NodaTime.LocalDate", "date")]
    public async Task Should_Read_The_Type_And_Its_Format(string attribute, string type, string? format)
    {
        var declared = Declare($"{attribute} public readonly partial record struct Sample;");

        var value = PrimitiveValue.Read(declared.Primitive);

        await declared.Messages.Should().BeEmpty();
        await value!.Type!.ToDisplayString().Should().BeEqualTo(type);
        await value.Format.Should().BeEqualTo(format);
    }

    [Test]
    public async Task Should_Read_No_Single_Value_Of_A_Value_Object() =>
        await PrimitiveValue.Read(Declare("[Money] public readonly partial record struct Sample;").Primitive).Should().BeEqualTo(new PrimitiveValue(null, null, null));

    [Test]
    [Arguments("[StrongId<short>]", "short", "a strong ID is a Guid, int, long or string")]
    [Arguments("[NumericPrimitive<Version>]", "System.Version", "the value must be a string, a number, a Guid, a date or time, or a NodaTime type")]
    [Arguments("[DatePrimitive(Kind = (DatePrimitiveKind)55)]", "55", "the type is not referenced")]
    public async Task Should_Report_A_Type_It_Can_Not_Have(string attribute, string type, string reason)
    {
        var declared = Declare($"{attribute} public readonly partial record struct Sample;");

        await PrimitiveValue.Read(declared.Primitive).Should().BeNull();
        await declared.Messages.Single().Should().StartWith("LPAD2101: ");
        await declared.Messages.Single().Should().Contain(type);
        await declared.Messages.Single().Should().Contain(reason);
    }

    [Test]
    public async Task Should_Report_A_NodaTime_Type_The_Project_Does_Not_Reference()
    {
        var declared = Declare("[DatePrimitive(Kind = (DatePrimitiveKind)100)] public readonly partial record struct Sample;", false);

        await PrimitiveValue.Read(declared.Primitive).Should().BeNull();
        await declared.Messages.Single().Should().Contain("Instant");
    }

    [Test]
    public async Task Should_Report_A_Birth_Date_That_Is_A_Time()
    {
        var declared = Declare("[BirthDate(Kind = DatePrimitiveKind.TimeOnly)] public readonly partial record struct Sample;");

        await PrimitiveValue.Read(declared.Primitive).Should().BeNull();
        await declared.Messages.Single().Should().Contain("[BirthDate] is a date: its Kind is DateOnly or LocalDate");
    }

    // One that has no effect is reported, and the strong ID is written all the same.
    [Test]
    [Arguments("[StrongId<Guid>]", 7, null)]
    [Arguments("[StrongId<Guid>(GuidVersion = 4)]", 4, null)]
    [Arguments("[StrongId<Guid>(GuidVersion = 5)]", null, "GuidVersion is 4 or 7, not 5")]
    [Arguments("[StrongId<int>(GuidVersion = 4)]", 4, "GuidVersion applies only to a strong ID of a Guid")]
    [Arguments("[Email]", 7, null)]
    public async Task Should_Read_The_Version_Of_New_Ids(string attribute, int? expected, string? problem)
    {
        var declared = Declare($"{attribute} public readonly partial record struct Sample;");

        await PrimitiveValue.Read(declared.Primitive)!.GuidVersion(declared.Primitive).Should().BeEqualTo(expected);
        await declared.Messages.Should().HaveCount(problem is null ? 0 : 1);
        if (problem is { }) await declared.Messages.Single().Should().Contain(problem);
    }
}
