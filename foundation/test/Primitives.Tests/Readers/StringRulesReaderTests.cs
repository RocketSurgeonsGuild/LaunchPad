using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Primitives.Tests.Readers;

/// <summary>The rules of a text: those of its kind, and those beside it.</summary>
public class StringRulesReaderTests : PrimitiveReaderTest
{
    private static StringRules Read(string attributes, string body = ";") => StringRulesReader.Read(Declare($"{attributes} public readonly partial record struct Sample{body}").Primitive);

    [Test]
    [Arguments("[StringPrimitive]", null, null, false, "LENGTH")]
    [Arguments("[StringPrimitive, MinLength(2), MaxLength(9)]", 2, 9, false, "LENGTH")]
    [Arguments("[StringPrimitive, Length(3, 7)]", 3, 7, false, "LENGTH")]
    // [Length] gives the error its code before [MinLength] and [MaxLength], in whichever order they are written.
    [Arguments("[StringPrimitive, Length(3, 7, ErrorCode = \"A\"), MaxLength(5, ErrorCode = \"B\")]", 3, 5, false, "A")]
    [Arguments("[StringPrimitive, MaxLength(5, ErrorCode = \"B\"), Length(3, 7, ErrorCode = \"A\")]", 3, 5, false, "A")]
    [Arguments("[StringPrimitive, MaxLength(5, ErrorCode = \"B\")]", null, 5, false, "B")]
    [Arguments("[StringPrimitive, ExactLength(4), MaxLength(9)]", 4, 4, true, "LENGTH")]
    [Arguments("[Username]", 3, 50, false, "LENGTH")]
    [Arguments("[Username(MaxLength = 20), MinLength(5)]", 5, 20, false, "LENGTH")]
    [Arguments("[CurrencyCode]", 3, 3, true, "LENGTH")]
    [Arguments("[CurrencyCode, MaxLength(9)]", 3, 9, false, "LENGTH")]
    [Arguments("[Email]", null, 320, false, "LENGTH")]
    public async Task Should_Read_The_Length(string attributes, int? min, int? max, bool isExact, string code)
    {
        var rules = Read(attributes);

        await (rules.MinLength, rules.MaxLength, rules.ExactLength, rules.LengthError.Code).Should().BeEqualTo((min, max, isExact, code));
    }

    [Test]
    [Arguments("[StringPrimitive]", "")]
    [Arguments("[StringPrimitive, Trim, LowerCase]", "Trim Lower")]
    [Arguments("[StringPrimitive, TrimStart, TrimEnd, NormalizeWhitespace]", "Start End Whitespace")]
    [Arguments("[Email]", "Trim Lower")]
    [Arguments("[IBAN]", "Trim Upper")]
    [Arguments("[Url, UpperCase]", "Trim Upper")]
    public async Task Should_Read_The_Normalizations(string attributes, string expected)
    {
        var rules = Read(attributes);

        (string Name, bool IsOn)[] all = [("Trim", rules.Trim), ("Start", rules.TrimStart), ("End", rules.TrimEnd), ("Lower", rules.LowerCase), ("Upper", rules.UpperCase), ("Whitespace", rules.NormalizeWhitespace)];
        await string.Join(' ', all.Where(static z => z.IsOn).Select(static z => z.Name)).Should().BeEqualTo(expected);
    }

    // A rule has its own error; what the kind checks has the kind's, with a code of its own where that says none.
    [Test]
    [Arguments("[StringPrimitive]", null, null)]
    [Arguments("[StringPrimitive, NotEmpty]", "EMPTY", null)]
    [Arguments("[StringPrimitive(ErrorCode = \"K\"), NotEmpty(ErrorMessage = \"none\")]", "EMPTY", "none")]
    [Arguments("[Email(ErrorMessage = \"bad\")]", "EMPTY", "bad")]
    [Arguments("[Email(ErrorCode = \"K\")]", "K", null)]
    [Arguments("[HexColor(ErrorCode = \"K\")]", null, null)]
    public async Task Should_Read_The_Error_Of_An_Empty_Text(string attributes, string? code, string? message) =>
        await Read(attributes).NotEmpty.Should().BeEqualTo(code is null ? null : new Check(code, message));

    [Test]
    public async Task Should_Check_The_Pattern_Of_The_Kind_First_And_Those_Of_The_Type_Last()
    {
        var patterns = Read("[IBAN, Regex(\"^A\", ErrorCode = \"R\"), Regex(\"(?i)b\")]", " { public static int Pattern0 => 1; [GeneratedRegex(\"c$\")] public static partial Regex Own(); }").Regexes;

        await string.Join(' ', patterns.Select(static z => z.Expression.Split('.')[^1])).Should().BeEqualTo("Iban Pattern1 Pattern2 Own()");
        await string.Join(' ', patterns.Select(static z => z.Error.Code)).Should().BeEqualTo("FORMAT R FORMAT FORMAT");
        await patterns.Select(static z => z.Described).Should().BeEquivalentTo([null, "^A", null, "c$"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("[Url]", "https http", null)]
    [Arguments("[Url(AllowedSchemes = [\"ftp\", \" \"])]", "ftp", null)]
    [Arguments("[Url(AllowedSchemes = [])]", "https http", null)]
    [Arguments("[CountryCode]", "", "Country")]
    [Arguments("[IBAN]", "", "Iban")]
    public async Task Should_Read_What_Only_Some_Kinds_Check(string attributes, string schemes, string? registry)
    {
        var rules = Read(attributes);

        await string.Join(' ', rules.AllowedSchemes).Should().BeEqualTo(schemes);
        await rules.Registry.Should().BeEqualTo(registry);
    }
}
