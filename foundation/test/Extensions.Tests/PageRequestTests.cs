using Rocket.Surgery.LaunchPad.Foundation;

namespace Extensions.Tests;

/// <summary>The page and page size a list operation reads, from what the request asks for and the limits of the application.</summary>
public class PageRequestTests
{
    private const int Default = 10;
    private const int Max = 100;

    [Test]
    [Arguments(null, 1)]
    [Arguments(0, 1)]
    [Arguments(-1, 1)]
    [Arguments(int.MinValue, 1)]
    [Arguments(1, 1)]
    [Arguments(7, 7)]
    [Arguments(int.MaxValue, int.MaxValue)]
    public async Task Should_Never_Answer_A_Page_Before_The_First(int? page, int expected) =>
        await new Pages(page, null).Within(Default, Max).Page.Should().BeEqualTo(expected);

    [Test]
    [Arguments(null, Default)]
    [Arguments(0, 1)]
    [Arguments(-1, 1)]
    [Arguments(int.MinValue, 1)]
    [Arguments(1, 1)]
    [Arguments(25, 25)]
    [Arguments(Max, Max)]
    [Arguments(Max + 1, Max)]
    [Arguments(int.MaxValue, Max)]
    public async Task Should_Keep_The_Page_Size_Within_The_Limits(int? pageSize, int expected)
    {
        await new Pages(null, pageSize).Within(Default, Max).PageSize.Should().BeEqualTo(expected);
        await new Cursor(null, pageSize).LimitWithin(Default, Max).Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments(null, null, 0)]
    [Arguments(1, 25, 0)]
    [Arguments(3, 25, 50)]
    [Arguments(-3, 25, 0)]
    // One more item than an int counts, and as many as the largest request asks for.
    [Arguments(21474838, 100, int.MaxValue)]
    [Arguments(int.MaxValue, int.MaxValue, int.MaxValue)]
    public async Task Should_Skip_The_Pages_Before(int? page, int? pageSize, int expected) => await new Pages(page, pageSize).Within(Default, Max).Skip.Should().BeEqualTo(expected);

    /// <summary>Limits that contradict each other are a mistake of the application, not of the caller.</summary>
    [Test]
    [Arguments(0, 100, "default")]
    [Arguments(-1, 100, "default")]
    [Arguments(10, 9, "max")]
    [Arguments(10, 0, "max")]
    public async Task Should_Refuse_Limits_That_Make_No_Sense(int defaultSize, int max, string parameter)
    {
        await ( await Assert.That(() => new Pages(1, 1).Within(defaultSize, max)).Throws<ArgumentOutOfRangeException>() )!.ParamName!.Should().StartWith(parameter);
        await ( await Assert.That(() => new Cursor(null, 1).LimitWithin(defaultSize, max)).Throws<ArgumentOutOfRangeException>() )!.ParamName!.Should().StartWith(parameter);
    }

    // Requests are records or record structs.
    private readonly record struct Pages(int? Page, int? PageSize) : IOffsetPageRequest;

    private sealed record Cursor(string? After, int? Limit) : ICursorPageRequest;
}
