using Sample.Pages.Tests.Helpers;
using Sample.Tests;

namespace Sample.Pages.Tests.Rockets;

/// <summary>The rockets page lists the rockets one page at a time, and links the pages around the one it shows.</summary>
public class RocketIndexTests : WebAppFixtureTest
{
    [Test]
    public Task Should_Show_A_Page_Of_Rockets_And_Link_The_Pages_Around_It() =>
        RocketIndexPage.Should_Show_The_Second_Of_Three_Pages(ServiceProvider, AlbaHost.Server.CreateClient(), page => $"/Rockets?pageNumber={page}", TestContext.CancellationToken);
}
