using System.Net;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Foundation.Tests;

/// <summary>
///     How often the clients of an application with LaunchPad's joints send a request that fails.
/// </summary>
public class StandardResilienceJointTests
{
    private const int Retried = 4;

    [Test]
    [Arguments("GET", Retried)]
    [Arguments("HEAD", Retried)]
    [Arguments("OPTIONS", Retried)]
    [Arguments("TRACE", Retried)]
    [Arguments("QUERY", Retried)]
    [Arguments("POST", 1)]
    [Arguments("PUT", 1)]
    [Arguments("PATCH", 1)]
    [Arguments("DELETE", 1)]
    [Arguments("LOCK", 1)]
    public async Task Should_Retry_Only_What_Is_Safe_To_Send_Twice(string method, int sent)
    {
        await ( await SendAsync(method, Failure.Status) ).Should().BeEqualTo(sent);
        await ( await SendAsync(method, Failure.Exception) ).Should().BeEqualTo(sent);
        await ( await SendAsync(method, Failure.Timeout) ).Should().BeEqualTo(sent);
    }

    [Test]
    public async Task Should_Retry_Every_Method_For_Every_Client_When_Told_To()
    {
        await ( await SendAsync("POST", Failure.Timeout, services => services.Configure<LaunchPadHttpClientOptions>(options => options.RetryUnsafeMethods = true)) ).Should().BeEqualTo(Retried);
        await ( await SendAsync("POST", Failure.Timeout, services => services.ConfigureHttpClientDefaults(http => http.RetryUnsafeMethods())) ).Should().BeEqualTo(Retried);
    }

    [Test]
    public async Task Should_Retry_Every_Method_For_One_Client_When_Told_To()
    {
        static void Configure(IServiceCollection services) => services.AddHttpClient("payments").RetryUnsafeMethods();

        await ( await SendAsync("POST", Failure.Timeout, Configure, "payments") ).Should().BeEqualTo(Retried);
        await ( await SendAsync("POST", Failure.Timeout, Configure, "other") ).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Leave_One_Client_Out_When_Every_Other_Retries_Every_Method()
    {
        static void Configure(IServiceCollection services)
        {
            services.AddHttpClient("payments").RetryUnsafeMethods(false);
            services.ConfigureHttpClientDefaults(http => http.RetryUnsafeMethods());
        }

        await ( await SendAsync("POST", Failure.Timeout, Configure, "payments") ).Should().BeEqualTo(1);
        await ( await SendAsync("POST", Failure.Timeout, Configure, "other") ).Should().BeEqualTo(Retried);
    }

    private static async Task<int> SendAsync(string method, Failure failure, Action<IServiceCollection>? configure = null, string client = "")
    {
        var services = await TestJoints.ApplyServicesAsync(await TestJoints.CreateBuilder().CreateAsync());
        // the test joints register a fake clock, which no timeout ends on
        services.AddSingleton(TimeProvider.System);
        configure?.Invoke(services);
        var server = new FailingServer(failure);
        services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => server));
        services.ConfigureAll<HttpStandardResilienceOptions>(
            options =>
            {
                options.Retry.Delay = TimeSpan.Zero;
                options.AttemptTimeout.Timeout = TimeSpan.FromMilliseconds(20);
            }
        );
        await using var provider = services.BuildServiceProvider();
        using var http = provider.GetRequiredService<IHttpClientFactory>().CreateClient(client);
        using var request = new HttpRequestMessage(new(method), "http://127.0.0.1/");
        try
        {
            using var response = await http.SendAsync(request);
            await response.StatusCode.Should().BeEqualTo(HttpStatusCode.ServiceUnavailable);
        }
        catch (Exception) when (failure is not Failure.Status)
        {
            // what the last attempt ended with
        }

        return server.Requests;
    }

    private enum Failure
    {
        Status,
        Exception,
        Timeout,
    }

    private sealed class FailingServer(Failure failure) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            if (failure is Failure.Exception) throw new HttpRequestException("no route to the server");
            if (failure is Failure.Timeout) await Task.Delay(Timeout.Infinite, cancellationToken);
            return new(HttpStatusCode.ServiceUnavailable);
        }
    }
}
