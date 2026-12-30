using Microsoft.Extensions.Primitives;

namespace Generators.Helpers.Tests;

/// <summary>When the generated HTTP servers answer a GET with 304, and what they tell a cache.</summary>
public class ConditionalGetTests
{
    [Test]
    [Arguments("\"7\"", "\"7\"", true)]
    [Arguments("\"7\"", "\"8\"", false)]
    [Arguments("\"7\"", "7", true)]
    // a weak entity tag on either side is compared by its value
    [Arguments("W/\"7\"", "\"7\"", true)]
    [Arguments("\"7\"", "W/\"7\"", true)]
    [Arguments("W/\"7\"", "W/\"7\"", true)]
    // a list
    [Arguments("\"7\"", "\"5\", \"6\", \"7\"", true)]
    [Arguments("\"7\"", "\"5\",W/\"7\"", true)]
    [Arguments("\"7\"", "5, 7 ,8", true)]
    [Arguments("\"7\"", ", ,\"7\"", true)]
    [Arguments("\"7\"", "\"5\", \"6\"", false)]
    // a comma inside a quoted entity tag belongs to it
    [Arguments("\"a,b\"", "\"a,b\"", true)]
    [Arguments("\"b\"", "\"a,b\"", false)]
    [Arguments("\"a\"", "\"a,b\"", false)]
    [Arguments("\"c\"", "\"a,b\", \"c\"", true)]
    [Arguments("\"7\"", "*", true)]
    [Arguments("\"7\"", "\"5\", *", true)]
    [Arguments("\"7\"", "\"*\"", false)]
    // not terminated
    [Arguments("\"7\"", "\"7", true)]
    [Arguments("\"7\"", "\"7, \"8\"", false)]
    [Arguments("\"7\"", "W/", false)]
    [Arguments("\"7\"", "", false)]
    [Arguments("\"7\"", null, false)]
    // values are compared by case
    [Arguments("\"a\"", "\"A\"", false)]
    // a text with a quote inside is no entity tag: cut short at the quote it would match another version
    [Arguments("\"a\"b\"", "\"a\"c\"", false)]
    [Arguments("\"a\"b\"", "\"a\"", false)]
    [Arguments("\"a\"b\"", "*", true)]
    // without an entity tag of its own the response matches * only
    [Arguments(null, "\"7\"", false)]
    [Arguments(null, "\"\"", false)]
    [Arguments(null, "*", true)]
    public async Task Should_Compare_The_Entity_Tag_With_If_None_Match(string? current, string? header, bool expected) =>
        await NotModified(current, header is null ? StringValues.Empty : header).Should().BeEqualTo(expected);

    [Test]
    public async Task Should_Read_Several_Headers_As_One_List()
    {
        await NotModified("\"7\"", new(["\"5\"", "\"7\""])).Should().BeTrue();
        await NotModified("\"7\"", new(["\"5\", \"6\"", "W/\"7\""])).Should().BeTrue();
        await NotModified("\"7\"", new(["\"5\"", "\"6\""])).Should().BeFalse();
    }

    [Test]
    [Arguments(null, "private, no-cache")]
    [Arguments("", "private, no-cache")]
    [Arguments("public, max-age=60", "public, max-age=60")]
    public async Task Should_Keep_The_Cache_Control_Of_The_Application(string? own, string expected)
    {
        var context = new DefaultHttpContext();
        if (own is { }) context.Response.Headers.CacheControl = own;

        ApiFormat.SetRevalidate(context.Response);

        await context.Response.Headers.CacheControl.ToString().Should().BeEqualTo(expected);
    }

    private static bool NotModified(string? current, StringValues header)
    {
        var context = new DefaultHttpContext();
        if (current is { }) context.Response.Headers.ETag = current;
        context.Request.Headers.IfNoneMatch = header;
        return ApiFormat.IsNotModified(context.Request, context.Response);
    }
}
