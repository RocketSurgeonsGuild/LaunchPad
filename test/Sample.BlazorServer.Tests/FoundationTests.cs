using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Validation;
using Sample.BlazorServer.Tests.Helpers;
using Sample.Core.Operations.Rockets;

namespace Sample.BlazorServer.Tests;

public class FoundationTests : WebAppFixtureTest
{
    [Test]
    public async Task Starts()
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync("/", TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Registers_The_Validators_Of_The_View_Models()
    {
        // the Create and Edit forms bind to the view models, and LaunchPadValidator requires their validators: scoped, as a view model is
        // validated as the request it makes, with that request's validator
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider
                                .GetRequiredService<IValidator<CreateRocket.RequestViewModel>>()
                                .ValidateAsync(new CreateRocket.RequestViewModel { SerialNumber = "" }, TestContext.CancellationToken);
        await result.Failures.ToArray().Select(z => z.Path).Should().Contain(nameof(CreateRocket.RequestViewModel.SerialNumber));
        await scope.ServiceProvider.GetService<IValidator<EditRocket.RequestViewModel>>().Should().NotBeNull();
    }

    [Test]
    public Task OpenApiDocuments_Match_The_Official_Schema() => OpenApiSchema.Check(AlbaHost.Server.CreateClient(), AlbaHost.Services, "v1", TestContext.CancellationToken);
}
