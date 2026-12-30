using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.AspNetCore;
using Serilog.Events;

namespace Serilog.AspNetCore.Tests;

public class RequestLoggingTests
{
    [Test]
    public async Task Should_Write_The_Request_Event_To_The_Serilog_Logger_In_The_Container()
    {
        await using var host = await RequestLoggingHost.StartAsync(app => app.MapGet("/ping", () => "pong"));

        await host.Client.GetAsync("/ping");

        var logEvent = await host.Sink.SingleRequestEventAsync();
        await logEvent.Level.Should().BeEqualTo(LogEventLevel.Information);
        await logEvent.Properties["RequestPath"].ToString().Should().BeEqualTo("\"/ping\"");
        await logEvent.Properties["StatusCode"].ToString().Should().BeEqualTo("200");
    }

    [Test]
    public async Task Should_Add_The_Request_Properties()
    {
        await using var host = await RequestLoggingHost.StartAsync(app => app.MapGet("/ping", () => "pong").WithDisplayName("Ping"));

        await host.Client.GetAsync("/ping?name=value");

        var properties = ( await host.Sink.SingleRequestEventAsync() ).Properties;
        await properties["Host"].ToString().Should().BeEqualTo("\"localhost\"");
        await properties["Protocol"].ToString().Should().BeEqualTo("\"HTTP/1.1\"");
        await properties["Scheme"].ToString().Should().BeEqualTo("\"http\"");
        await properties["EndpointName"].ToString().Should().BeEqualTo("\"Ping\"");
        await properties.Should().ContainKey("ContentType");
    }

    [Test]
    public async Task Should_Leave_Out_The_Query_String_By_Default()
    {
        await using var host = await RequestLoggingHost.StartAsync(app => app.MapGet("/ping", () => "pong"));

        await host.Client.GetAsync("/ping?access_token=secret");

        var logEvent = await host.Sink.SingleRequestEventAsync();
        await logEvent.Properties.Should().NotContainKey("QueryString");
        await string.Join(", ", logEvent.Properties.Select(property => $"{property.Key}: {property.Value}")).Should().NotContain("secret");
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Add_The_Query_String_When_The_Application_Asks_For_It([Matrix(true, false)] bool inConfiguration)
    {
        await using var host = await RequestLoggingHost.StartAsync(
            app => app.MapGet("/ping", () => "pong"),
            builder =>
            {
                if (inConfiguration) builder.Configuration["LaunchPad:RequestLogging:IncludeQueryString"] = "true";
                else builder.Services.Configure<LaunchPadRequestLoggingOptions>(options => options.IncludeQueryString = true);
            }
        );

        await host.Client.GetAsync("/ping?name=value");

        await ( await host.Sink.SingleRequestEventAsync() ).Properties["QueryString"].ToString().Should().BeEqualTo("\"?name=value\"");
    }

    // At startup, and not when the first request with a query string is logged.
    [Test]
    public async Task Should_Not_Start_With_A_Setting_That_Is_Not_A_Boolean()
    {
        await Assert.That(
                         async () => await RequestLoggingHost.StartAsync(
                             app => app.MapGet("/ping", () => "pong"),
                             builder => builder.Configuration["LaunchPad:RequestLogging:IncludeQueryString"] = "yes"
                         )
                     )
                    .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task Should_Leave_Out_An_Empty_Query_String()
    {
        await using var host = await RequestLoggingHost.StartAsync(
            app => app.MapGet("/ping", () => "pong"),
            builder => builder.Services.Configure<LaunchPadRequestLoggingOptions>(options => options.IncludeQueryString = true)
        );

        await host.Client.GetAsync("/ping");

        await ( await host.Sink.SingleRequestEventAsync() ).Properties.Should().NotContainKey("QueryString");
    }

    [Test]
    public async Task Should_Log_A_Server_Error_As_An_Error()
    {
        await using var host = await RequestLoggingHost.StartAsync(app => app.MapGet("/fail", () => Results.StatusCode(503)));

        await host.Client.GetAsync("/fail");

        await ( await host.Sink.SingleRequestEventAsync() ).Level.Should().BeEqualTo(LogEventLevel.Error);
    }

    [Test]
    public async Task Should_Log_A_Client_Error_As_Information()
    {
        await using var host = await RequestLoggingHost.StartAsync(app => app.MapGet("/missing", () => Results.NotFound()));

        await host.Client.GetAsync("/missing");

        await ( await host.Sink.SingleRequestEventAsync() ).Level.Should().BeEqualTo(LogEventLevel.Information);
    }

    [Test]
    public async Task Should_Log_An_Unhandled_Exception_As_An_Error()
    {
        await using var host = await RequestLoggingHost.StartAsync(
            app => app.MapGet("/throw", string () => throw new InvalidOperationException("boom"))
        );

        try
        {
            await host.Client.GetAsync("/throw");
        }
        catch (InvalidOperationException)
        {
            // the test server rethrows what the application did not handle
        }

        var logEvent = await host.Sink.SingleRequestEventAsync();
        await logEvent.Level.Should().BeEqualTo(LogEventLevel.Error);
        await logEvent.Exception.Should().BeOfType(typeof(InvalidOperationException));
    }

    [Test]
    public async Task Should_Log_A_Health_Check_As_Verbose()
    {
        await using var host = await RequestLoggingHost.StartAsync(app => app.MapHealthChecks("/health"));

        await host.Client.GetAsync("/health");

        await ( await host.Sink.SingleRequestEventAsync() ).Level.Should().BeEqualTo(LogEventLevel.Verbose);
    }

    [Test]
    public async Task Should_Add_The_Action_To_The_Request_Event_Of_An_Mvc_Action()
    {
        await using var host = await RequestLoggingHost.StartAsync(app => app.MapControllers());

        await host.Client.GetAsync("/request-logging/42");

        var properties = ( await host.Sink.SingleRequestEventAsync() ).Properties;
        await properties["ActionName"].ToString().Should().Contain(nameof(RequestLoggingController.Get));
        await properties.Should().ContainKey("ActionId");
        await properties["RouteData"].ToString().Should().Contain("RequestLogging");
        await properties["ValidationState"].ToString().Should().BeEqualTo("True");
    }
}

[ApiController]
[Route("request-logging")]
public class RequestLoggingController : ControllerBase
{
    [HttpGet("{id:int}")]
    public ActionResult<int> Get(int id) => id;
}
