using HotChocolate;
using HotChocolate.Execution;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;

namespace Authorization.HotChocolate.Tests;

/// <summary>The caller of an operation that code runs itself, while alice's HTTP request is around it.</summary>
public class InProcessCallerTests
{
    private const string Query = "{ whoAmI whoAmIInItsScope }";

    private static async Task<string> Run(IServiceProvider application, Action<OperationRequestBuilder> configure)
    {
        var executor = await application.GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync(cancellationToken: Application.Cancellation);
        var request = OperationRequestBuilder.New().SetDocument(Query);
        configure(request);
        await using var result = await executor.ExecuteAsync(request.Build(), Application.Cancellation);
        var data = System.Text.Json.Nodes.JsonNode.Parse(result.ExpectOperationResult().ToJson())!["data"]!;
        return $"{data["whoAmI"]}, {data["whoAmIInItsScope"]}";
    }

    private static async Task<string> AskedByAlice(Func<IServiceProvider, Task<string>> run)
    {
        await using var app = await Application.Start(map: app => app.MapGet("/run", () => run(app.Services)));
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-User", Application.Alice);
        return await client.GetStringAsync(new Uri("/run", UriKind.Relative), Application.Cancellation);
    }

    [Test]
    public async Task Should_Have_The_Caller_Of_The_Scope_It_Was_Given()
    {
        var who = await AskedByAlice(
            async application =>
            {
                await using var bobs = application.CreateAsyncScope();
                bobs.ServiceProvider.GetRequiredService<AccessGuard>().TryGive(_ => new(HeaderAuthenticationHandler.User(Application.Bob)));
                return await Run(application, request => request.SetServices(bobs.ServiceProvider));
            }
        );
        await who.Should().BeEqualTo("bob, bob");
    }

    [Test]
    public async Task Should_Have_No_Caller_In_A_Scope_Of_Nobody()
    {
        var who = await AskedByAlice(
            async application =>
            {
                await using var nobodys = application.CreateAsyncScope();
                return await Run(application, request => request.SetServices(nobodys.ServiceProvider));
            }
        );
        await who.Should().BeEqualTo("Unauthorized, Unauthorized");
    }

    /// <summary>Hot Chocolate opens a scope then, and no transport said whose it is. A user the code only names is no caller either.</summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Have_No_Caller_Without_A_Scope(bool named)
    {
        var who = await AskedByAlice(
            application => Run(
                application,
                request =>
                {
                    if (named) request.SetUser(HeaderAuthenticationHandler.User(Application.Bob)).Features.Set(HeaderAuthenticationHandler.User(Application.Bob));
                }
            )
        );
        await who.Should().BeEqualTo("Unauthorized, Unauthorized");
    }

    /// <summary>What says that Hot Chocolate opened the scope doesn't replace the caller of one that has one.</summary>
    [Test]
    public async Task Should_Keep_The_Caller_Of_A_Scope()
    {
        var who = await AskedByAlice(
            async application =>
            {
                await using var bobs = application.CreateAsyncScope();
                bobs.ServiceProvider.GetRequiredService<AccessGuard>().TryGive(_ => new(HeaderAuthenticationHandler.User(Application.Bob)));
                return await Run(
                    application,
                    request =>
                    {
                        request.SetServices(bobs.ServiceProvider);
                        request.Features.Set(application.GetRequiredService<IServiceScopeFactory>());
                        request.Features.Set(HeaderAuthenticationHandler.User(Application.Alice));
                    }
                );
            }
        );
        await who.Should().BeEqualTo("bob, bob");
    }
}
