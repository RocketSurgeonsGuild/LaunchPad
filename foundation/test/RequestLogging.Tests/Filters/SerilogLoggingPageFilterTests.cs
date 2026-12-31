using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.RazorPages.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Filters;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Hosting;

namespace RequestLogging.Tests.Filters;

public class SerilogLoggingPageFilterTests
{
    [Test]
    public async Task Should_Add_The_Selected_Page_Handler_To_The_Request_Event()
    {
        var properties = await Collect(new() { Name = "Submit", MethodInfo = typeof(SerilogLoggingPageFilterTests).GetMethod(nameof(OnPostSubmit), BindingFlags.NonPublic | BindingFlags.Static)! });

        await properties.Should().Contain(x => x.Name == "RazorPageHandler" && x.Value.ToString() == "\"Submit\"");
    }

    [Test]
    public async Task Should_Leave_Out_The_Page_Handler_When_None_Was_Selected() => await ( await Collect(null) ).Should().All(x => x.Name != "RazorPageHandler");

    // The page handler the selected handler descriptor stands for.
    private static void OnPostSubmit()
    {
        // Only its MethodInfo is used; the filter never invokes the handler
    }

    private static async Task<LogEventProperty[]> Collect(HandlerMethodDescriptor? handler)
    {
        // the context binds the properties through its logger, and the static one (when it has none) binds nothing
        using var logger = new LoggerConfiguration().CreateLogger();
        var diagnosticContext = new DiagnosticContext(logger);
        using var collector = diagnosticContext.BeginCollection();
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new CompiledPageActionDescriptor());
        var context = new PageHandlerSelectedContext(new PageContext(actionContext), [], new object()) { HandlerMethod = handler };

        new SerilogLoggingPageFilter(diagnosticContext).OnPageHandlerSelected(context);

        await collector.TryComplete(out var properties, out _).Should().BeTrue();
        return [.. properties ?? []];
    }
}
