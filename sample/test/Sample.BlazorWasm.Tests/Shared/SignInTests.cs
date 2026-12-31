using System.Net;
using System.Text;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sample.BlazorWasm.Tests.Helpers;

using IndexPage = Sample.BlazorWasm.Pages.Rockets.Index;
using MainLayout = Sample.BlazorWasm.Shared.MainLayout;

namespace Sample.BlazorWasm.Tests.Shared;

/// <summary>The calls to Sample.Minimal have the token the user pasted, and the page is made anew when it changes.</summary>
public class SignInTests
{
    private static CancellationToken Cancellation => TUnit.Core.TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Load_The_Page_Again_Once_Signed_In()
    {
        AccessToken? token = null;
        var client = IRocketsClient.Mock();
        client.ListRockets(Any(), Any(), Any(), Any())
              .Returns(() => new OffsetPageOfRocketModel { Items = [new() { Sn = token?.Value ?? "nobody", Type = RocketType.Falcon9 }], Page = 1, PageSize = 10, TotalCount = 1 });
        await using var context = await PageContext.Create(client.Object, Cancellation);
        context.Services.AddAccessToken();
        token = context.Services.GetRequiredService<AccessToken>();
        var layout = context.Render<MainLayout>(
            static parameters => parameters.Add(static z => z.Body, static builder =>
            {
                builder.OpenComponent<IndexPage>(0);
                builder.CloseComponent();
            })
        );
        await layout.WaitForStateAsync(() => layout.Markup.Contains("nobody", StringComparison.Ordinal));

        await layout.Find("#access-token").ChangeAsync(new() { Value = " token of alice " });
        await layout.Find("form").SubmitAsync();

        await layout.WaitForStateAsync(() => layout.Markup.Contains("token of alice", StringComparison.Ordinal));
        await layout.FindAll("#access-token").Count.Should().BeEqualTo(0);

        await layout.Find("form").SubmitAsync();

        await layout.WaitForStateAsync(() => layout.Markup.Contains("nobody", StringComparison.Ordinal));
        await token.Value.Should().BeNull();
    }

    [Test]
    public async Task Should_Send_The_Token_To_The_Rockets_And_To_Nobody_Else()
    {
        var sent = new List<string>();
        var services = new ServiceCollection();
        services.AddServiceDiscovery();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection([new("services:minimal:https:0", "https://localhost:7001")]).Build());
        services.AddSingleton(RocketsClientJson.Settings);
        services.AddRocketsClient(static options => options.BaseAddress = "https+http://minimal").ConfigurePrimaryHttpMessageHandler(() => new Recorder(sent));
        services.AddAccessToken();
        services.AddHttpClient("OtlpTraceExporter").ConfigurePrimaryHttpMessageHandler(() => new Recorder(sent));
        await using var provider = services.BuildServiceProvider();
        var rockets = provider.GetRequiredService<IRocketsClient>();
        using var exporter = provider.GetRequiredService<IHttpClientFactory>().CreateClient("OtlpTraceExporter");
        var token = provider.GetRequiredService<AccessToken>();

        foreach (var value in (string?[])[null, "alice", " "])
        {
            token.Use(value);
            await rockets.ListRockets(null, null, null, Cancellation);
            using var answer = await exporter.GetAsync("https://localhost:7001/_otlp/v1/traces", Cancellation);
        }

        await string.Join('\n', sent).Should().BeEqualTo(
            """
            /v1/rockets: Bearer
            /_otlp/v1/traces: none
            /v1/rockets: Bearer alice
            /_otlp/v1/traces: none
            /v1/rockets: Bearer
            /_otlp/v1/traces: none
            """
        );
    }

    private sealed class Recorder(List<string> sent) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            sent.Add($"{request.RequestUri!.AbsolutePath}: {request.Headers.Authorization?.ToString().Trim() ?? "none"}");
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"items":[],"page":1,"pageSize":10,"totalCount":0}""", Encoding.UTF8, "application/json") }
            );
        }
    }
}
