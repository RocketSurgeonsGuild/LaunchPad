using System.Text.Json;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Extensions.Tests;

/// <summary>How many pages an offset paged list has, from the size and total count of one of its pages.</summary>
public class OffsetPageTests
{
    [Test]
    [Arguments(25L, 10, 3)]
    [Arguments(30L, 10, 3)]
    [Arguments(31L, 10, 4)]
    [Arguments(1L, 10, 1)]
    [Arguments(0L, 10, 1)]
    [Arguments(25L, 0, 1)]
    [Arguments(25L, -5, 1)]
    [Arguments(long.MaxValue, 1, int.MaxValue)]
    public async Task Should_Count_The_Pages(long totalCount, int pageSize, int pageCount)
    {
        await OffsetPages.Count(totalCount, pageSize).Should().BeEqualTo(pageCount);
        await new OffsetPage<string>([], 1, pageSize, totalCount).PageCount.Should().BeEqualTo(pageCount);
    }

    [Test]
    public async Task Should_Not_Send_The_Page_Count()
    {
        var json = JsonSerializer.Serialize(new OffsetPage<int>([1], 1, 10, 25), JsonSerializerOptions.Web);

        await json.Should().BeEqualTo("""{"items":[1],"page":1,"pageSize":10,"totalCount":25}""");
    }
}
