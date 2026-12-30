using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Sample.Core.Domain;
using Sample.Minimal.Tests.Helpers;

using RocketType = Sample.Core.Domain.RocketType;

namespace Sample.Minimal.Tests.Rockets;

/// <summary>
///     The headers the generated endpoints carry the rockets' entity tags and the create operation's idempotency key in: <c>ETag</c> on a read,
///     304 for an <c>If-None-Match</c> that is current, 412 for an <c>If-Match</c> that isn't, and the first answer again for an
///     <c>Idempotency-Key</c> sent twice.
/// </summary>
public class RocketHeaderTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Send_The_ETag_Of_A_Rocket()
    {
        var rocket = await SeedRocketAsync();
        using var http = AlbaHost.Server.CreateClient();

        using var response = await http.GetAsync(new Uri($"/v1/rockets/{rocket.Id.Value}", UriKind.Relative));

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await response.Headers.ETag!.Tag.Should().BeEqualTo($"\"{rocket.Version}\"");
    }

    [Test]
    public async Task Should_Answer_NotModified_For_The_Current_ETag()
    {
        var rocket = await SeedRocketAsync();
        using var http = AlbaHost.Server.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"/v1/rockets/{rocket.Id.Value}", UriKind.Relative));
        request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue($"\"{rocket.Version}\""));

        using var response = await http.SendAsync(request);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.NotModified);
    }

    [Test]
    public async Task Should_Answer_PreconditionFailed_For_A_Stale_If_Match()
    {
        var rocket = await SeedRocketAsync();
        var read = rocket.Version;
        using var http = AlbaHost.Server.CreateClient();
        using var first = await PutAsync(http, rocket, "atlasV", read);
        await first.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);

        using var stale = await PutAsync(http, rocket, "falconHeavy", read);

        await stale.StatusCode.Should().BeEqualTo(HttpStatusCode.PreconditionFailed);
        await first.Headers.ETag!.Tag.Should().NotBeEqualTo($"\"{read}\"");
    }

    [Test]
    public async Task Should_Replay_The_Answer_For_A_Repeated_Idempotency_Key()
    {
        using var http = AlbaHost.Server.CreateClient();

        using var first = await PostAsync(http, "launch-rocket-1");
        using var second = await PostAsync(http, "launch-rocket-1");

        await first.StatusCode.Should().BeEqualTo(HttpStatusCode.Created);
        await second.StatusCode.Should().BeEqualTo(HttpStatusCode.Created);
        await second.Headers.Location.Should().BeEqualTo(first.Headers.Location);
        await ( await second.Content.ReadAsStringAsync() ).Should().BeEqualTo(await first.Content.ReadAsStringAsync());
        await using var scope = ServiceProvider.CreateAsyncScope();
        await ( await scope.ServiceProvider.GetRequiredService<RocketDbContext>().Rockets.CountAsync() ).Should().BeEqualTo(1);
    }

    private static async Task<HttpResponseMessage> PutAsync(HttpClient http, ReadyRocket rocket, string type, Guid ifMatch)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri($"/v1/rockets/{rocket.Id.Value}", UriKind.Relative))
        {
            Content = JsonContent.Create(new JsonObject { ["serialNumber"] = rocket.SerialNumber, ["type"] = type }),
        };
        request.Headers.IfMatch.Add(new EntityTagHeaderValue($"\"{ifMatch}\""));
        return await http.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient http, string idempotencyKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/v1/rockets", UriKind.Relative))
        {
            Content = JsonContent.Create(new JsonObject { ["serialNumber"] = "12345678901234", ["type"] = "falcon9" }),
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        return await http.SendAsync(request);
    }

    private async Task<ReadyRocket> SeedRocketAsync()
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rocket = new ReadyRocket { Type = RocketType.Falcon9, SerialNumber = "12345678901234" };
        context.Add(rocket);
        await context.SaveChangesAsync();
        return rocket;
    }
}
