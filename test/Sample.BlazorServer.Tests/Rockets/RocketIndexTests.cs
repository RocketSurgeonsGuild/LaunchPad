using System.Net;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Sample.BlazorServer.Tests.Helpers;
using Sample.Core;
using Sample.Core.Domain;

namespace Sample.BlazorServer.Tests.Rockets;

/// <summary>The prerendered rockets page lists the rockets one page at a time, and links the pages around the one it shows.</summary>
public class RocketIndexTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Show_A_Page_Of_Rockets_And_Link_The_Pages_Around_It()
    {
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            context.AddRange(new RocketFaker().Generate(25));
            await context.SaveChangesAsync(TestContext.CancellationToken);
        }

        List<string> serialNumbers;
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            serialNumbers = await context.Rockets.OrderBy(z => z.SerialNumber).Select(z => z.SerialNumber).ToListAsync(TestContext.CancellationToken);
        }

        using var response = await AlbaHost.Server.CreateClient().GetAsync("/rockets?page=2", TestContext.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await html.Should().Contain("Page 2 of 3");
        await html.Should().Contain(serialNumbers[10]);
        await html.Should().NotContain(serialNumbers[9]);
        await html.Should().Contain("href=\"/rockets?page=1\"");
        await html.Should().Contain("href=\"/rockets?page=3\"");
    }
}
