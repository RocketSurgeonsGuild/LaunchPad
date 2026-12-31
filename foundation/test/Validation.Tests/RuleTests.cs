using System.Collections.Immutable;
using System.Text.RegularExpressions;

using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Validation.Tests;

public partial class RuleTests
{
    private enum Fuel
    {
        Kerosene = 1,
        Methane = 2,
    }

    [GeneratedRegex("^[A-Z]{2}-[0-9]+$")]
    private static partial Regex SerialNumber { get; }

    [Test]
    public async Task Should_Leave_Null_To_NotNull()
    {
        await Rule.NotNull<string?>(null).Should().BeFalse();
        await Rule.NotNull("a").Should().BeTrue();
        await Rule.Null<int?>(null).Should().BeTrue();
        await Rule.Null<int?>(1).Should().BeFalse();

        await Rule.MinLength(null, 3).Should().BeTrue();
        await Rule.MaxLength((int[]?)null, 3).Should().BeTrue();
        await Rule.GreaterThan(null, 3).Should().BeTrue();
        await Rule.GreaterThan(null, "a").Should().BeTrue();
        await Rule.Matches(null, SerialNumber).Should().BeTrue();
        await Rule.EmailAddress(null).Should().BeTrue();
        await Rule.Url(null).Should().BeTrue();
        await Rule.IsInEnum((Fuel?)null).Should().BeTrue();
        await Rule.PrecisionScale(null, 4, 2).Should().BeTrue();
    }

    [Test]
    [Arguments(null, true, true, true, true)]
    [Arguments(2, true, true, false, false)]
    [Arguments(3, false, true, false, true)]
    [Arguments(4, false, false, true, true)]
    public async Task Should_Compare_A_Number_That_May_Be_Null(int? value, bool less, bool atMost, bool greater, bool atLeast)
    {
        await Rule.LessThan(value, 3).Should().BeEqualTo(less);
        await Rule.LessThanOrEqualTo(value, 3).Should().BeEqualTo(atMost);
        await Rule.GreaterThan(value, 3).Should().BeEqualTo(greater);
        await Rule.GreaterThanOrEqualTo(value, 3).Should().BeEqualTo(atLeast);
    }

    [Test]
    public async Task Should_Know_What_Is_Empty()
    {
        await Rule.NotEmpty(null).Should().BeFalse();
        await Rule.NotEmpty("  ").Should().BeFalse();
        await Rule.NotEmpty("a").Should().BeTrue();
        await Rule.NotEmpty(Guid.Empty).Should().BeFalse();
        await Rule.NotEmpty(Guid.NewGuid()).Should().BeTrue();
        await Rule.NotEmpty(0).Should().BeFalse();
        await Rule.NotEmpty((int?)null).Should().BeFalse();
        await Rule.NotEmpty(Array.Empty<int>()).Should().BeFalse();
        await Rule.NotEmpty(new List<int> { 1, }).Should().BeTrue();
        await Rule.NotEmpty(default(ImmutableArray<int>)).Should().BeFalse();
        await Rule.NotEmpty(ImmutableArray.Create(1)).Should().BeTrue();
        await Rule.NotEmpty(Enumerable.Range(0, 0)).Should().BeFalse();
        await Rule.NotEmpty((object)"  ").Should().BeFalse();

        await Rule.Empty("").Should().BeTrue();
        await Rule.Empty("a").Should().BeFalse();
        await Rule.Empty(Array.Empty<int>()).Should().BeTrue();

        await Rule.NotDefault(Guid.Empty).Should().BeFalse();
        await Rule.NotDefault(default(DateOnly)).Should().BeFalse();
        await Rule.NotDefault(new DateOnly(2026, 1, 1)).Should().BeTrue();
    }

    [Test]
    public async Task Should_Measure_Strings_And_Collections()
    {
        await Rule.MinLength("ab", 3).Should().BeFalse();
        await Rule.MinLength("abc", 3).Should().BeTrue();
        await Rule.MaxLength("abcd", 3).Should().BeFalse();
        await Rule.MaxLength("abc", 3).Should().BeTrue();
        await Rule.Length("ab", 3, 5).Should().BeFalse();
        await Rule.Length("abcdef", 3, 5).Should().BeFalse();
        await Rule.Length("abcd", 3, 5).Should().BeTrue();
        await Rule.Length("abc", 3, 5).Should().BeTrue();
        await Rule.Length("abcde", 3, 5).Should().BeTrue();

        await Rule.MinLength(new List<int> { 1, 2, }, 3).Should().BeFalse();
        await Rule.MaxLength(new List<int> { 1, 2, 3, 4, }, 3).Should().BeFalse();
        await Rule.MaxLength(ImmutableArray.Create(1, 2, 3), 3).Should().BeTrue();
        await Rule.Length(Enumerable.Range(0, 4), 3, 5).Should().BeTrue();
        await Rule.Length(Enumerable.Range(0, 6), 3, 5).Should().BeFalse();
        await Rule.Length(Enumerable.Range(0, 3), 3, 5).Should().BeTrue();
        await Rule.Length(Enumerable.Range(0, 5), 3, 5).Should().BeTrue();
        await Rule.Length(new List<int> { 1, 2, }, 3, 5).Should().BeFalse();
        await Rule.Length(new List<int> { 1, 2, 3, }, 3, 5).Should().BeTrue();
        await Rule.Length(new List<int> { 1, 2, 3, 4, 5, }, 3, 5).Should().BeTrue();
        await Rule.Length(new List<int> { 1, 2, 3, 4, 5, 6, }, 3, 5).Should().BeFalse();
    }

    [Test]
    public async Task Should_Not_Enumerate_Past_The_Bound()
    {
        await Rule.MaxLength(Forever(), 3).Should().BeFalse();
        await Rule.MinLength(Forever(), 3).Should().BeTrue();

        static IEnumerable<int> Forever()
        {
            while (true)
            {
                yield return 1;
            }
        }
    }

    [Test]
    public async Task Should_Compare()
    {
        await Rule.Equal(1, 1).Should().BeTrue();
        await Rule.Equal("a", "b").Should().BeFalse();
        await Rule.NotEqual(1, 1).Should().BeFalse();

        await Rule.GreaterThan(2, 1).Should().BeTrue();
        await Rule.GreaterThan(1, 1).Should().BeFalse();
        await Rule.GreaterThan((int?)1, 1).Should().BeFalse();
        await Rule.GreaterThanOrEqualTo(1, 1).Should().BeTrue();
        await Rule.GreaterThanOrEqualTo((decimal?)0.5m, 1m).Should().BeFalse();
        await Rule.LessThan(1, 1).Should().BeFalse();
        await Rule.LessThan(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 2)).Should().BeTrue();
        await Rule.LessThanOrEqualTo("b", "a").Should().BeFalse();
        await Rule.LessThanOrEqualTo((long?)1, 1).Should().BeTrue();

        await Rule.InclusiveBetween(1, 1, 5).Should().BeTrue();
        await Rule.InclusiveBetween(5, 1, 5).Should().BeTrue();
        await Rule.InclusiveBetween((int?)6, 1, 5).Should().BeFalse();
        await Rule.ExclusiveBetween(1, 1, 5).Should().BeFalse();
        await Rule.ExclusiveBetween(3, 1, 5).Should().BeTrue();
        await Rule.ExclusiveBetween((int?)5, 1, 5).Should().BeFalse();
    }

    [Test]
    [Arguments(null, true, true)]
    [Arguments(0, false, false)]
    [Arguments(1, true, false)]
    [Arguments(2, true, true)]
    [Arguments(4, true, true)]
    [Arguments(5, true, false)]
    [Arguments(6, false, false)]
    public async Task Should_Know_The_Ends_Of_A_Range_Of_A_Number_That_May_Be_Null(int? value, bool inclusive, bool exclusive)
    {
        await Rule.InclusiveBetween(value, 1, 5).Should().BeEqualTo(inclusive);
        await Rule.ExclusiveBetween(value, 1, 5).Should().BeEqualTo(exclusive);
        if (value is not { } number) return;
        await Rule.InclusiveBetween(number, 1, 5).Should().BeEqualTo(inclusive);
        await Rule.ExclusiveBetween(number, 1, 5).Should().BeEqualTo(exclusive);
    }

    [Test]
    [Arguments("ada@example.com", true)]
    [Arguments("ada", false)]
    [Arguments("@example.com", false)]
    [Arguments("ada@", false)]
    [Arguments("ada@@example.com", false)]
    [Arguments("ada lovelace@example.com", false)]
    public async Task Should_Recognise_An_Email_Address(string value, bool valid) => await Rule.EmailAddress(value).Should().BeEqualTo(valid);

    [Test]
    [Arguments("https://example.com/a?b=c", true)]
    [Arguments("http://localhost:5000", true)]
    [Arguments("ftp://example.com", false)]
    [Arguments("/relative", false)]
    [Arguments("example.com", false)]
    public async Task Should_Recognise_A_Url(string value, bool valid) => await Rule.Url(value).Should().BeEqualTo(valid);

    [Test]
    public async Task Should_Match_A_Pattern()
    {
        await Rule.Matches("AB-123", SerialNumber).Should().BeTrue();
        await Rule.Matches("ab-123", SerialNumber).Should().BeFalse();
    }

    [Test]
    public async Task Should_Know_The_Values_Of_An_Enumeration()
    {
        await Rule.IsInEnum(Fuel.Methane).Should().BeTrue();
        await Rule.IsInEnum((Fuel)7).Should().BeFalse();
        await Rule.IsInEnum((Fuel?)0).Should().BeFalse();
    }

    [Test]
    [Arguments("12.34", 4, 2, true)]
    [Arguments("123.4", 4, 2, false)]
    [Arguments("1.234", 4, 2, false)]
    [Arguments("0.12", 2, 2, true)]
    [Arguments("-99.99", 4, 2, true)]
    [Arguments("100", 4, 2, false)]
    [Arguments("0", 4, 2, true)]
    [Arguments("79228162514264337593543950335", 29, 0, true)]
    [Arguments("79228162514264337593543950335", 28, 0, false)]
    public async Task Should_Check_Precision_And_Scale(string value, int precision, int scale, bool valid) =>
        await Rule.PrecisionScale(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), precision, scale).Should().BeEqualTo(valid);
}
