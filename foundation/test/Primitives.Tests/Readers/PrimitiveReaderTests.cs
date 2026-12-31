using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Primitives.Tests.Readers;

/// <summary>Which declarations are read, and what each shape has.</summary>
public class PrimitiveReaderTests : PrimitiveReaderTest
{
    private static (PrimitiveModel? Model, string[] Messages) Read(string source)
    {
        var declared = Declare(source);
        var (model, diagnostics) = PrimitiveReader.Read(declared.Primitive.Type, declared.Syntax, declared.Primitive.Attribute, declared.Primitive.Compilation, CancellationToken.None);
        return (model, Describe(diagnostics));
    }

    // The analyzers say what is wrong with these: the generator only leaves them alone.
    [Test]
    [Arguments("[Email] public readonly record struct Sample;")]
    [Arguments("[Email] public partial class Sample;")]
    [Arguments("[SmartEnum<int>] public partial class Sample;")]
    [Arguments("[SmartEnum<int>] public sealed partial record Sample;")]
    public async Task Should_Leave_A_Type_Of_Another_Shape_To_The_Analyzers(string source)
    {
        var (model, messages) = Read(source);

        await model.Should().BeNull();
        await messages.Should().BeEmpty();
    }

    [Test]
    [Arguments("[Email, Phone] public readonly partial record struct Sample;", "LPAD2102", "Email, Phone")]
    [Arguments("public partial class Box<T> { [Email] public readonly partial record struct Sample; }", "LPAD2103", "can't be nested in a generic type (Box)")]
    // What a part refuses leaves the type out.
    [Arguments("[StrongId<short>] public readonly partial record struct Sample;", "LPAD2101", "short")]
    [Arguments("[StrongId<Guid>(GuidVersion = 5)] public readonly partial record struct Sample;", "LPAD2103", "GuidVersion")]
    [Arguments("[ValueObject] public readonly partial record struct Sample;", "LPAD2103", "at least one value")]
    [Arguments("[SmartEnum<int>] public closed partial class Sample { public static readonly Sample Small = new(1); }", "LPAD2104", "Small")]
    public async Task Should_Report_What_It_Leaves_Out(string source, string id, string text)
    {
        var (model, messages) = Read(source);

        await model.Should().BeNull();
        await messages.Single().Should().StartWith(id);
        await messages.Single().Should().Contain(text);
    }

    [Test]
    [Arguments("[Email]", true, false, false)]
    [Arguments("[StrongId<string>]", true, false, false)]
    [Arguments("[StrongId<int>, PrimitiveRange(1, 5)]", false, true, false)]
    // A text has no range, whatever says so.
    [Arguments("[NumericPrimitive<string>, PrimitiveRange(\"1\", \"5\")]", false, false, false)]
    [Arguments("[StrongId<string>, PrimitiveRange(\"1\", \"5\")]", true, false, false)]
    [Arguments("[Age]", false, true, false)]
    [Arguments("[BirthDate]", false, false, true)]
    [Arguments("[Money(Min = 1)]", false, true, false)]
    // The range of money is that of its own settings.
    [Arguments("[Money, PrimitiveRange(1, 5)]", false, false, false)]
    public async Task Should_Have_The_Rules_Of_Its_Shape(string attributes, bool hasStrings, bool hasRange, bool hasDates)
    {
        var (model, messages) = Read($"{attributes} public readonly partial record struct Sample;");

        await messages.Should().BeEmpty();
        await (model!.Strings is { }, model.Range is { }, model.Dates is { }).Should().BeEqualTo((hasStrings, hasRange, hasDates));
    }

    [Test]
    [Arguments("[BirthDate]", true, false, 150, false)]
    [Arguments("[BirthDate(MaxAge = 99)]", true, false, 99, false)]
    [Arguments("[ExpirationDate]", false, true, null, false)]
    [Arguments("[BusinessDate]", false, false, null, true)]
    [Arguments("[BusinessDate(AllowWeekends = true)]", false, false, null, false)]
    [Arguments("[DatePrimitive(PastOnly = true)]", true, false, null, false)]
    public async Task Should_Read_When_A_Date_May_Be(string attribute, bool pastOnly, bool futureOnly, int? maxAge, bool weekdaysOnly)
    {
        var dates = Read($"{attribute} public readonly partial record struct Sample;").Model!.Dates!;

        await (dates.PastOnly, dates.FutureOnly, dates.MaxAge, dates.WeekdaysOnly).Should().BeEqualTo((pastOnly, futureOnly, maxAge, weekdaysOnly));
    }
}
