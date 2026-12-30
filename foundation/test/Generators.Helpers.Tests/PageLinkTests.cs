using Rocket.Surgery.LaunchPad.Foundation;

namespace Generators.Helpers.Tests;

/// <summary>The <c>Link</c> header the generated HTTP servers send with a page.</summary>
public class PageLinkTests
{
    [Test]
    // an exact multiple of the page size has no page after its last full one
    [Arguments(1, 10, 30L, "first=1 next=2 last=3")]
    [Arguments(3, 10, 30L, "first=1 prev=2 last=3")]
    [Arguments(3, 10, 31L, "first=1 prev=2 next=4 last=4")]
    [Arguments(1, 10, 10L, "first=1 last=1")]
    [Arguments(1, 10, 0L, "first=1 last=1")]
    // past the end: the page before it is the last one there is
    [Arguments(9, 10, 30L, "first=1 prev=3 last=3")]
    [Arguments(5, 10, 0L, "first=1 prev=1 last=1")]
    [Arguments(1, 0, 30L, "first=1 last=1")]
    [Arguments(2, 0, 30L, "first=1 prev=1 last=1")]
    // before the first page: the page after it is the first one
    [Arguments(0, 10, 30L, "first=1 next=1 last=3")]
    [Arguments(-5, 10, 30L, "first=1 next=1 last=3")]
    [Arguments(int.MinValue, 10, 0L, "first=1 next=1 last=1")]
    // more items than the numbers of the pages reach
    [Arguments(1, 1, long.MaxValue, "first=1 next=2 last=2147483647")]
    [Arguments(1, 1000, long.MaxValue, "first=1 next=2 last=2147483647")]
    public async Task Should_Link_The_Pages_Around_One(int page, int pageSize, long totalCount, string expected)
    {
        var context = Request("/rockets", "");

        ApiFormat.SetOffsetPageLinks(context, "page", page, OffsetPages.Count(totalCount, pageSize));

        var links = context.Response.Headers["Link"].ToString().Split(", ").Select(link => link.Split("; "));
        await string.Join(' ', links.Select(link => $"{link[1]["rel=\"".Length..^1]}={link[0]["</rockets?page=".Length..^1]}")).Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments("", "abc", "</rockets?after=abc>; rel=\"next\"")]
    [Arguments("", "a b&c=d/é>\"", "</rockets?after=a%20b%26c%3Dd%2F%C3%A9%3E%22>; rel=\"next\"")]
    [Arguments("", "eyJpZCI6MX0+/w==", "</rockets?after=eyJpZCI6MX0%2B%2Fw%3D%3D>; rel=\"next\"")]
    // the cursor is set where it was, and only once
    [Arguments("?limit=5&after=old&name=Falcon", "new", "</rockets?limit=5&after=new&name=Falcon>; rel=\"next\"")]
    [Arguments("?after=1&after=2&limit=5", "new", "</rockets?after=new&limit=5>; rel=\"next\"")]
    [Arguments("?After=1", "new", "</rockets?After=new>; rel=\"next\"")]
    // every value of a repeated parameter stays
    [Arguments("?tag=a&tag=b%20c&limit=5", "new", "</rockets?tag=a&tag=b%20c&limit=5&after=new>; rel=\"next\"")]
    [Arguments("?flag&empty=", "new", "</rockets?flag=&empty=&after=new>; rel=\"next\"")]
    [Arguments("?a%26b=c%3Dd", "new", "</rockets?a%26b=c%3Dd&after=new>; rel=\"next\"")]
    public async Task Should_Link_The_Next_Page_With_The_Query_String_Of_The_Request(string query, string next, string expected)
    {
        var context = Request("/rockets", query);

        ApiFormat.SetCursorPageLinks(context, "after", next);

        await context.Response.Headers["Link"].ToString().Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Link_No_Page_After_The_Last()
    {
        var context = Request("/rockets", "?after=abc");

        ApiFormat.SetCursorPageLinks(context, "after", null);

        await context.Response.Headers.ContainsKey("Link").Should().BeFalse();
    }

    [Test]
    public async Task Should_Link_Below_The_Path_Base_Of_The_Application()
    {
        var context = Request("/v1/rockets/Saturn V", "");
        context.Request.PathBase = "/space port";

        ApiFormat.SetCursorPageLinks(context, "after", "abc");
        ApiFormat.SetOffsetPageLinks(context, "page", 1, 1);

        await context.Response.Headers["Link"].ToArray().Should().BeEquivalentTo(
            [
                "</space%20port/v1/rockets/Saturn%20V?after=abc>; rel=\"next\"",
                "</space%20port/v1/rockets/Saturn%20V?page=1>; rel=\"first\", </space%20port/v1/rockets/Saturn%20V?page=1>; rel=\"last\"",
            ],
            CollectionOrdering.Matching
        );
    }

    private static DefaultHttpContext Request(string path, string query)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.QueryString = new(query);
        return context;
    }
}
