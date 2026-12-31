using Rocket.Surgery.LaunchPad.Foundation;

namespace Extensions.Tests;

/// <summary>Whether the current version is among the entity tags a caller sent.</summary>
public class EntityTagsTests
{
    [Test]
    [Arguments(new[] { "a", "b" }, "b", true)]
    [Arguments(new[] { "a", "b" }, "c", false)]
    [Arguments(new[] { "a" }, "A", false)]
    [Arguments(new[] { "a" }, null, false)]
    [Arguments(new string[0], "a", false)]
    [Arguments(null, "a", false)]
    // The quotes and the weak prefix count on neither side.
    [Arguments(new[] { "W/\"a\"" }, "a", true)]
    [Arguments(new[] { "a" }, "W/\"a\"", true)]
    [Arguments(new[] { "\"a\"" }, "W/\"a\"", true)]
    [Arguments(new[] { "W/a" }, "a", false)]
    [Arguments(new[] { "\"" }, "\"", true)]
    [Arguments(new[] { "\"" }, "", false)]
    public async Task Should_Find_A_Text(string[]? tags, string? current, bool expected) => await tags.ContainsEntityTag(current).Should().BeEqualTo(expected);

    [Test]
    public async Task Should_Find_Bytes_By_What_They_Are()
    {
        IReadOnlyList<byte[]> tags = [[1, 2], [3]];

        await tags.ContainsEntityTag([3]).Should().BeTrue();
        await tags.ContainsEntityTag([1]).Should().BeFalse();
        await tags.ContainsEntityTag(null).Should().BeFalse();
        await ( (IReadOnlyList<byte[]>?)null ).ContainsEntityTag([3]).Should().BeFalse();
    }

    [Test]
    public async Task Should_Find_A_Value()
    {
        IReadOnlyList<long> tags = [7, 8];

        await tags.ContainsEntityTag(8).Should().BeTrue();
        await tags.ContainsEntityTag(9).Should().BeFalse();
        await ( (long[]?)null ).ContainsEntityTag(0).Should().BeFalse();
        // no version is not a version, whatever the caller sent
        await new Uri?[] { null }.ContainsEntityTag(null).Should().BeFalse();
    }
}
