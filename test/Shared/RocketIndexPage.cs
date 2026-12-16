using System.Net;

namespace Sample.Tests;

/// <summary>
///     What a server rendered rockets page shows of a list of 25 rockets, 10 to a page: the second page, and links to the first and third. The
///     Blazor Server and Razor Pages samples name the page in their query strings differently, so each test says how.
/// </summary>
internal static class RocketIndexPage
{
    /// <summary>Seeds 25 rockets, asks for the second page, and checks what it shows.</summary>
    /// <param name="services">The application's services.</param>
    /// <param name="client">A client of the application.</param>
    /// <param name="pageAddress">The address of a page of rockets, by its number.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static async Task Should_Show_The_Second_Of_Three_Pages(
        IServiceProvider services,
        HttpClient client,
        Func<int, string> pageAddress,
        CancellationToken cancellationToken
    )
    {
        var serialNumbers = await SampleData.SeedRockets(services, 25, cancellationToken);

        using var response = await client.GetAsync(pageAddress(2), cancellationToken);
        var html = await response.Content.ReadAsStringAsync(cancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await html.Should().Contain("Page 2 of 3");
        await html.Should().Contain(serialNumbers[10]);
        await html.Should().NotContain(serialNumbers[9]);
        await html.Should().Contain($"href=\"{pageAddress(1)}\"");
        await html.Should().Contain($"href=\"{pageAddress(3)}\"");
    }
}
