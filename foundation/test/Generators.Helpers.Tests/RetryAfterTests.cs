namespace Generators.Helpers.Tests;

/// <summary>What the generated HTTP servers send as <c>Retry-After</c>.</summary>
public class RetryAfterTests
{
    [Test]
    [Arguments(null, null)]
    [Arguments(0L, "0")]
    [Arguments(-5L, "0")]
    [Arguments(120L, "120")]
    [Arguments(long.MaxValue, "9223372036854775807")]
    public async Task Should_Write_Seconds(long? seconds, string? expected) => await Written(response => ApiFormat.SetRetryAfter(response, seconds)).Should().BeEqualTo(expected);

    // Rounded up, so that a client never comes back too early.
    [Test]
    [Arguments(null, null)]
    [Arguments(0d, "0")]
    [Arguments(0.001d, "1")]
    [Arguments(1.5d, "2")]
    [Arguments(2d, "2")]
    [Arguments(-0.5d, "0")]
    [Arguments(-90d, "0")]
    public async Task Should_Write_A_Duration_In_Whole_Seconds(double? seconds, string? expected) =>
        await Written(response => ApiFormat.SetRetryAfter(response, seconds is { } value ? TimeSpan.FromSeconds(value) : null)).Should().BeEqualTo(expected);

    [Test]
    public async Task Should_Write_The_Longest_And_Shortest_Duration()
    {
        await Written(response => ApiFormat.SetRetryAfter(response, TimeSpan.MaxValue)).Should().BeEqualTo("922337203686");
        await Written(response => ApiFormat.SetRetryAfter(response, TimeSpan.MinValue)).Should().BeEqualTo("0");
    }

    private static string? Written(Action<HttpResponse> write)
    {
        var context = new DefaultHttpContext();
        write(context.Response);
        return context.Response.Headers.TryGetValue("Retry-After", out var written) ? written.ToString() : null;
    }
}
