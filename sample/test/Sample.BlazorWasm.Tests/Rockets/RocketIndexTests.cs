using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Sample.BlazorWasm.Tests.Helpers;

using IndexPage = Sample.BlazorWasm.Pages.Rockets.Index;

namespace Sample.BlazorWasm.Tests.Rockets;

/// <summary>The rockets page asks Sample.Minimal for the page of its query string, and links the pages around the one it shows.</summary>
public class RocketIndexTests
{
    [Test]
    public async Task Should_Show_A_Page_Of_Rockets_And_Link_The_Pages_Around_It()
    {
        var client = IRocketsClient.Mock();
        client.ListRockets(Any(), 2, Any(), Any())
              .Returns(
                   new OffsetPageOfRocketModel
                   {
                       Items = [new() { Id = Guid.NewGuid(), Sn = "SN-0000000011", Type = RocketType.Falcon9 }],
                       Page = 2,
                       PageSize = 10,
                       TotalCount = 25,
                   }
               );
        await using var context = await PageContext.Create(client.Object, TUnit.Core.TestContext.Current!.Execution.CancellationToken);

        context.Services.GetRequiredService<NavigationManager>().NavigateTo("rockets?page=2");

        var page = context.Render<IndexPage>();

        await page.WaitForStateAsync(() => page.Markup.Contains("SN-0000000011", StringComparison.Ordinal));
        await page.Markup.Should().Contain("Page 2 of 3");
        await page.Find("a[href='rockets?page=1']").TextContent.Should().BeEqualTo("Previous");
        await page.Find("a[href='rockets?page=3']").TextContent.Should().BeEqualTo("Next");
    }

    [Test]
    public async Task Should_Show_One_Page_When_There_Are_No_Rockets()
    {
        var client = IRocketsClient.Mock();
        client.ListRockets(Any(), Any(), Any(), Any()).Returns(new OffsetPageOfRocketModel { Items = [], Page = 1, PageSize = 10, TotalCount = 0, });
        await using var context = await PageContext.Create(client.Object, TUnit.Core.TestContext.Current!.Execution.CancellationToken);

        var page = context.Render<IndexPage>();

        await page.WaitForStateAsync(() => page.Markup.Contains("Page 1 of 1", StringComparison.Ordinal));
        await page.FindAll("a[href^='rockets?page=']").Count.Should().BeEqualTo(0);
    }
}
