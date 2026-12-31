using System.Net;
using System.Security.Claims;

using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Sample.SignIn;
using Sample.Testing;

namespace Sample.BlazorServer.Tests;

/// <summary>Who may open the application, and what it shows a user who may not see the rockets.</summary>
public class AccessTests : WebAppFixtureTest<Program>
{
    [Test]
    public async Task Should_Open_Nothing_But_The_Sign_In_And_The_Documents_For_A_Visitor()
    {
        var answers = await AlbaHost.CallAll(AlbaHost.Server.CreateClient(), TestContext.CancellationToken);

        var open = answers.Where(static z => z.Value is not ( HttpStatusCode.Redirect or HttpStatusCode.Unauthorized )).Select(static z => $"{z.Key} {(int)z.Value}");
        await string.Join('\n', open).Should().BeEqualTo("""
            GET /openapi/{documentName}.json 404
            GET /scalar/favicon.svg 200
            GET /scalar/scalar.aspnetcore.js 200
            GET /scalar/scalar.js 200
            GET /scalar/{documentName?} 200
            GET /sign-in 200
            """);
    }

    [Test]
    public async Task Should_Say_Who_May_Not_See_The_Rockets()
    {
        await SampleData.CreateRocket(ServiceProvider, "12345678901234", TestContext.CancellationToken);

        var page = await AlbaHost.CreateClient([]).GetStringAsync("/rockets", TestContext.CancellationToken);

        await page.Should().Contain("role=\"alert\"").And.NotContain("12345678901234");
    }

    [Test]
    [Arguments(479, true)]
    [Arguments(480, false)]
    public async Task Should_End_The_Sign_In_Of_A_Page_That_Stays_Open(int minutes, bool signedIn)
    {
        var signedInAt = DateTimeOffset.FromUnixTimeSeconds(1800000000);
        var user = new ClaimsPrincipal(new ClaimsIdentity([new(SignInModel.SignedInAt, "1800000000")], "test"));
        var clock = new Clock(signedInAt.AddMinutes(minutes));
        using var page = new LooksOften(clock);
        var changed = new SemaphoreSlim(0);
        page.AuthenticationStateChanged += _ => changed.Release();

        page.SetAuthenticationState(Task.FromResult(new AuthenticationState(user)));

        // the first change is the user of the page, and the second its end
        await changed.WaitAsync(TestContext.CancellationToken);
        if (signedIn) await clock.Asked(3).WaitAsync(TestContext.CancellationToken);
        else await changed.WaitAsync(TestContext.CancellationToken);
        await ( ( await page.GetAuthenticationStateAsync() ).User.Identity?.IsAuthenticated is true ).Should().BeEqualTo(signedIn);
    }

    [Test]
    public async Task Should_Look_At_The_Sign_In_Of_Each_Page()
    {
        await using var scope = ServiceProvider.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>().Should().BeOfType(typeof(SignInRevalidation));
    }

    /// <summary>The application's own, without the five minutes between two looks.</summary>
    private sealed class LooksOften(TimeProvider time) : SignInRevalidation(NullLoggerFactory.Instance, time), IDisposable
    {
        protected override TimeSpan RevalidationInterval => TimeSpan.FromMilliseconds(10);

        void IDisposable.Dispose() => Dispose(true);
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        private readonly SemaphoreSlim _asked = new(0);

        public override DateTimeOffset GetUtcNow()
        {
            _asked.Release();
            return now;
        }

        public async Task Asked(int times)
        {
            for (var i = 0; i < times; i++) await _asked.WaitAsync();
        }
    }
}
