using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events.AsyncApi;

namespace Events.AsyncApi.Tests;

/// <summary>
///     The AsyncAPI documents stand beside the OpenAPI ones, and change nothing about them, whichever is registered first.
/// </summary>
public partial class OpenApiTests
{
    [Test]
    public async Task Should_Leave_The_Events_Out_Of_OpenApi()
    {
        await using var app = await Application.Start(static builder => builder.Services.AddOpenApi("internal"));

        foreach (var name in new[] { "v1", "internal" })
        {
            var document = await app.Document(name, "openapi");

            await document.Should().Contain("\"openapi\"");
            await document.Should().NotContain("/events/");
            await document.Should().NotContain("/asyncapi/");
        }
    }

    // Scalar opens the first document of its list.
    [Test]
    public async Task Should_List_The_Documents_In_The_Viewer_After_The_OpenApi_Ones()
    {
        await using var app = await Application.Start(static builder => builder.Services.AddOpenApi("internal"));

        var page = await app.GetTestClient().GetStringAsync(new Uri("/scalar/", UriKind.Relative));
        using var configuration = JsonDocument.Parse(Configuration.Match(page).Groups["configuration"].Value);
        var sources = configuration.RootElement.GetProperty("sources").EnumerateArray().Select(static z => $"{z.GetProperty("title")}: {z.GetProperty("url")}").ToArray();

        await sources[..2].Should().BeEquivalentTo(["v1: openapi/v1.json", "internal: openapi/internal.json"]);
        await sources[2..].Should().BeEquivalentTo(
            [
                "internal events: asyncapi/internal.json",
                "internal-v3 events: asyncapi/internal-v3.json",
                "internal-v4 events: asyncapi/internal-v4.json",
                "internal-v5 events: asyncapi/internal-v5.json",
                "private events: asyncapi/private.json",
                "private-v3 events: asyncapi/private-v3.json",
                "public-v2 events: asyncapi/public-v2.json",
            ]
        );
    }

    // Under native AOT every OpenAPI document answers 500 with the provider Bielu puts in place of OpenAPI's.
    [Test]
    [Arguments("before")]
    [Arguments("after")]
    [Arguments("both")]
    [Arguments("never")]
    public async Task Should_Leave_The_Services_Of_OpenApi_As_They_Are(string openApi)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        if (openApi is "before" or "both") services.AddOpenApi("first");
        services.AddLogging();
        ServiceDescriptor[] before = [.. services];

        services.AddLaunchEvents().AddCrewEvents().AddLaunchPadAsyncApi();
        await services.Take(before.Length).SequenceEqual(before).Should().BeTrue();
        if (openApi is "after" or "both") services.AddOpenApi("second");

        var providers = services.Where(static z => z.ServiceType.FullName == "Microsoft.Extensions.ApiDescriptions.IDocumentProvider")
                                .Where(static z => z.ServiceType.Assembly.GetName().Name == "Microsoft.AspNetCore.OpenApi")
                                .ToArray();
        await providers.Should().HaveCount(openApi == "never" ? 0 : 1);
        await providers.All(static z => z.ImplementationType?.Assembly.GetName().Name == "Microsoft.AspNetCore.OpenApi").Should().BeTrue();
    }

    [Test]
    public async Task Should_Add_Each_Document_Once()
    {
        var services = new ServiceCollection();
        services.AddLaunchEvents().AddLaunchPadAsyncApi();
        services.AddCrewEvents().AddLaunchPadAsyncApi();

        await services.Select(static z => z.IsKeyedService ? null : z.ImplementationInstance as ApiDocument).OfType<ApiDocument>().Select(static z => z.Title)
                      .Should().BeEquivalentTo(["internal events", "public-v2 events", "private events"]);
    }

    // initialize('%2Fscalar%2F', false, { ... }, '')
    [GeneratedRegex(@"initialize\(\s*'[^']*',\s*(true|false),\s*(?<configuration>\{.*\}),\s*'[^']*'\)", RegexOptions.Singleline | RegexOptions.ExplicitCapture)]
    private static partial Regex Configuration { get; }
}
