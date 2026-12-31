using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks;

namespace AspNetCore.Tests.HealthChecks;

public class HealthCheckEndpointTests
{
    [Test]
    public async Task Should_Write_The_Health_Report_As_Json()
    {
        await using var host = await HealthCheckHost.StartAsync(configure: builder => builder.Services.AddHealthChecks().AddCheck("db", () => HealthCheckResult.Healthy("fine")));

        using var response = await host.GetAsync("/health");

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await response.Content.Headers.ContentType!.MediaType.Should().BeEqualTo("application/json");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        await document.RootElement.GetProperty("status").GetString().Should().BeEqualTo("Healthy");
        await document.RootElement.GetProperty("entries").GetProperty("db").GetProperty("description").GetString().Should().BeEqualTo("fine");
    }

    // System.Text.Json flushes the writer after each value it writes, which a response's stream refuses.
    [Test]
    public async Task Should_Write_What_A_Health_Check_Measured()
    {
        var data = new Dictionary<string, object> { ["waiting"] = 3, ["age"] = TimeSpan.FromMinutes(1) };
        await using var host = await HealthCheckHost.StartAsync(configure: builder => builder.Services.AddHealthChecks().AddCheck("outbox", () => HealthCheckResult.Healthy(data: data)));

        using var response = await host.GetAsync("/health");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var written = document.RootElement.GetProperty("entries").GetProperty("outbox").GetProperty("data");
        await written.GetProperty("waiting").GetInt32().Should().BeEqualTo(3);
        await written.GetProperty("age").GetString().Should().BeEqualTo("00:01:00");
    }

    // Liveness runs no health check: the application answering is all it says.
    [Test]
    public async Task Should_Answer_Live_Without_Running_The_Health_Checks()
    {
        await using var host = await HealthCheckHost.StartAsync(configure: builder => builder.Services.AddHealthChecks().AddCheck("db", () => HealthCheckResult.Unhealthy()));

        using var live = await host.GetAsync("/health/live");
        using var ready = await host.GetAsync("/health/ready");
        using var report = await host.GetAsync("/health");

        await live.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await live.Content.ReadAsStringAsync() ).Should().BeEqualTo("Healthy");
        await ready.StatusCode.Should().BeEqualTo(HttpStatusCode.ServiceUnavailable);
        await ( await ready.Content.ReadAsStringAsync() ).Should().BeEqualTo("Unhealthy");
        await report.StatusCode.Should().BeEqualTo(HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task Should_Answer_Degraded_With_200_By_Default()
    {
        await using var host = await HealthCheckHost.StartAsync(configure: builder => builder.Services.AddHealthChecks().AddCheck("db", () => HealthCheckResult.Degraded()));

        using var ready = await host.GetAsync("/health/ready");

        await ready.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await ready.Content.ReadAsStringAsync() ).Should().BeEqualTo("Degraded");
    }

    [Test]
    public async Task Should_Map_The_Endpoints_And_Status_Codes_From_Configuration()
    {
        await using var host = await HealthCheckHost.StartAsync(
            new Dictionary<string, string?>
            {
                ["LaunchPad:HealthChecks:Path"] = "/status",
                ["LaunchPad:HealthChecks:LivePath"] = "alive",
                ["LaunchPad:HealthChecks:ReadyPath"] = "ok",
                ["LaunchPad:HealthChecks:ResultStatusCodes:Degraded"] = "503",
            },
            builder => builder.Services.AddHealthChecks().AddCheck("db", () => HealthCheckResult.Degraded())
        );

        using var report = await host.GetAsync("/status");
        using var live = await host.GetAsync("/status/alive");
        using var ready = await host.GetAsync("/status/ok");
        using var old = await host.GetAsync("/health");

        await report.StatusCode.Should().BeEqualTo(HttpStatusCode.ServiceUnavailable);
        await live.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ready.StatusCode.Should().BeEqualTo(HttpStatusCode.ServiceUnavailable);
        await old.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
    }

    // A fallback policy makes every endpoint that says nothing require an authenticated user; the health checks still answer probes.
    [Test]
    public async Task Should_Allow_Anonymous_Requests_Under_A_Fallback_Policy()
    {
        await using var host = await HealthCheckHost.StartAsync(
            configure: builder =>
            {
                builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
                builder.Services.AddAuthorization(options => options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
            }
        );

        using var ping = await host.GetAsync("/ping");
        using var report = await host.GetAsync("/health");
        using var live = await host.GetAsync("/health/live");
        using var ready = await host.GetAsync("/health/ready");

        await ping.StatusCode.Should().BeEqualTo(HttpStatusCode.Redirect);
        await report.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await live.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ready.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    // The in-memory test server binds no port, so an application with a health port answers everything there, and WebApplicationFactory tests keep working.
    [Test]
    public async Task Should_Serve_Everything_On_The_Test_Server_When_A_Port_Is_Set()
    {
        await using var host = await HealthCheckHost.StartAsync(new Dictionary<string, string?> { ["LaunchPad:HealthChecks:Port"] = "8081" });

        using var ping = await host.GetAsync("/ping");
        using var live = await host.GetAsync("/health/live");

        await ping.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await live.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Should_Bind_The_Port_From_Configuration()
    {
        await using var host = await HealthCheckHost.StartAsync(new Dictionary<string, string?> { ["LaunchPad:HealthChecks:Port"] = "8081" });

        await host.Services.GetRequiredService<IOptions<LaunchPadHealthCheckOptions>>().Value.Port.Should().BeEqualTo(8081);
    }

    // LaunchPad's validation validates the options when the host starts, so a bad port stops the application instead of the first request.
    [Test]
    [Arguments("0")]
    [Arguments("70000")]
    public async Task Should_Not_Start_With_A_Port_Out_Of_Range(string port)
    {
        var exception = await Assert.ThrowsAsync<OptionsValidationException>(
            async () => await HealthCheckHost.StartAsync(new Dictionary<string, string?> { ["LaunchPad:HealthChecks:Port"] = port })
        );
        await exception!.OptionsType.Should().BeEqualTo(typeof(LaunchPadHealthCheckOptions));
        await exception.Failures.Should().Contain("Port: Port must be between 1 and 65535");
    }

    [Test]
    public async Task Should_Not_Start_With_A_Port_That_Is_Not_A_Number()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await HealthCheckHost.StartAsync(new Dictionary<string, string?> { ["LaunchPad:HealthChecks:Port"] = "health" })
        );
        await exception!.Message.Should().Contain("LaunchPad:HealthChecks:Port");
    }

    // What a check says of itself stays; what an exception says can name servers and users.
    [Test]
    [Arguments("Production", null, false)]
    [Arguments("Staging", null, false)]
    [Arguments("Development", null, true)]
    [Arguments("Production", "true", true)]
    [Arguments("Development", "false", false)]
    public async Task Should_Show_Exceptions_In_Development_Or_When_Told_To(string environment, string? include, bool shown)
    {
        var configuration = new Dictionary<string, string?> { ["environment"] = environment };
        if (include is { }) configuration["LaunchPad:HealthChecks:IncludeExceptions"] = include;
        await using var host = await HealthCheckHost.StartAsync(configuration, AddFailingChecks);

        using var response = await host.GetAsync("/health");

        await AssertReportAsync(await response.Content.ReadAsStringAsync(), shown);
    }

    // The request says it came in on the port, but the server doesn't listen on it, so the report is where everybody can ask for it.
    [Test]
    public async Task Should_Not_Show_Exceptions_For_A_Port_The_Server_Does_Not_Listen_On()
    {
        await using var host = await HealthCheckHost.StartAsync(
            new Dictionary<string, string?> { ["LaunchPad:HealthChecks:Port"] = "8081", ["environment"] = "Production" },
            builder =>
            {
                AddFailingChecks(builder);
                builder.Services.AddSingleton<IStartupFilter>(new LocalPort(8081));
            }
        );

        using var response = await host.GetAsync("/health");

        await AssertReportAsync(await response.Content.ReadAsStringAsync(), shown: false);
    }

    [Test]
    [Arguments("Path", "")]
    [Arguments("Path", "health")]
    [Arguments("Path", "/")]
    [Arguments("Path", "/health/")]
    [Arguments("Path", "/health check")]
    [Arguments("Path", "/{health}")]
    [Arguments("Path", "/{health")]
    [Arguments("Path", "/health?full")]
    [Arguments("Path", "/health/..")]
    [Arguments("LivePath", "")]
    [Arguments("LivePath", "//live")]
    [Arguments("ReadyPath", "")]
    [Arguments("ReadyPath", "{ready")]
    public async Task Should_Not_Start_With_A_Path_That_Is_Not_One(string setting, string path)
    {
        var exception = await Assert.ThrowsAsync<OptionsValidationException>(
            async () => await HealthCheckHost.StartAsync(new Dictionary<string, string?> { [$"LaunchPad:HealthChecks:{setting}"] = path })
        );
        await exception!.Message.Should().Contain($"LaunchPad:HealthChecks:{setting} must be a path");
    }

    [Test]
    public async Task Should_Take_A_Path_Of_Several_Segments()
    {
        await using var host = await HealthCheckHost.StartAsync(
            new Dictionary<string, string?> { ["LaunchPad:HealthChecks:Path"] = "/ops/health-v1", ["LaunchPad:HealthChecks:LivePath"] = "/probes/live" }
        );

        using var live = await host.GetAsync("/ops/health-v1/probes/live");

        await live.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    // A value JSON has no number for, which the options know the type of.
    [Test]
    public async Task Should_Write_A_Value_That_Has_No_Json_As_Text()
    {
        await using var host = await HealthCheckHost.StartAsync(
            configure: builder => builder.Services.AddHealthChecks().AddCheck("ratio", () => HealthCheckResult.Healthy(data: new Dictionary<string, object> { ["ratio"] = double.NaN }))
        );

        using var response = await host.GetAsync("/health");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        await document.RootElement.GetProperty("entries").GetProperty("ratio").GetProperty("data").GetProperty("ratio").GetString().Should().BeEqualTo("NaN");
    }

    private sealed class LocalPort(int port) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.Use(
                    (context, inner) =>
                    {
                        context.Connection.LocalPort = port;
                        return inner(context);
                    }
                );
                next(app);
            };
    }

    internal static void AddFailingChecks(WebApplicationBuilder builder) => builder
                                                                            .Services.AddHealthChecks()
                                                                            .AddCheck("threw", () => throw new InvalidOperationException("secret-host refused"), tags: ["ready"])
                                                                            .AddCheck("own", () => HealthCheckResult.Unhealthy("The database did not answer", new InvalidOperationException("secret-host refused")))
                                                                            .AddCheck("none", () => HealthCheckResult.Unhealthy(null, new InvalidOperationException("secret-host refused")))
                                                                            .AddCheck("quoted", () => HealthCheckResult.Unhealthy("Failed: secret-host refused", new InvalidOperationException("secret-host refused")))
                                                                            .AddCheck("inner", () => HealthCheckResult.Unhealthy("secret-host refused", new AggregateException("all of them", new IOException("disk"), new InvalidOperationException("secret-host refused"))))
                                                                            .AddCheck(
                                                                                 "text",
                                                                                 () => HealthCheckResult.Unhealthy("Text", new InvalidOperationException("secret-host refused"), new Dictionary<string, object> { ["error"] = "secret-host refused", ["attempts"] = "3" })
                                                                             )
                                                                            .AddCheck(
                                                                                 "data",
                                                                                 () => HealthCheckResult.Unhealthy(data: new Dictionary<string, object> { ["cause"] = new InvalidOperationException("secret-host refused"), ["attempts"] = 3 })
                                                                             );

    internal static async Task AssertReportAsync(string report, bool shown)
    {
        using var document = JsonDocument.Parse(report);
        var entries = document.RootElement.GetProperty("entries");
        foreach (var entry in entries.EnumerateObject())
        {
            await entry.Value.GetProperty("status").GetString().Should().BeEqualTo("Unhealthy");
            await entry.Value.TryGetProperty("duration", out _).Should().BeTrue();
        }

        await entries.GetProperty("threw").GetProperty("tags")[0].GetString().Should().BeEqualTo("ready");
        await entries.GetProperty("own").GetProperty("description").GetString().Should().BeEqualTo("The database did not answer");
        await entries.GetProperty("data").GetProperty("data").TryGetProperty("attempts", out _).Should().BeTrue();
        await entries.GetProperty("text").GetProperty("data").GetProperty("attempts").GetString().Should().BeEqualTo("3");
        if (shown)
        {
            await entries.GetProperty("threw").GetProperty("exception").GetString()!.Should().Contain("InvalidOperationException: secret-host refused");
            await entries.GetProperty("none").GetProperty("description").GetString().Should().BeEqualTo("secret-host refused");
            await report.Should().Contain("cause");
        }
        else
        {
            await report.Should().NotContain("secret-host");
            await report.Should().NotContain("InvalidOperationException");
            await report.Should().NotContain("exception");
        }
    }
}
