using Microsoft.AspNetCore.Http.Features;

namespace Generators.Helpers.Tests;

/// <summary>What the generated HTTP servers tell a cache about an answer only its caller may see.</summary>
public class PrivateGetTests
{
    [Test]
    [Arguments(null, "private")]
    [Arguments("", "private")]
    [Arguments("no-store", "no-store")]
    public async Task Should_Keep_The_Answer_Private_Unless_The_Application_Says_What_To_Do(string? own, string expected)
    {
        var starting = new Starting();
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(starting);

        ApiFormat.KeepPrivate(context.Response);
        // the handler runs after it, and has the last word
        if (own is { }) context.Response.Headers.CacheControl = own;
        await context.Response.Headers.CacheControl.ToString().Should().BeEqualTo(own ?? "");
        await starting.Start();

        await context.Response.Headers.CacheControl.ToString().Should().BeEqualTo(expected);
    }

    // DefaultHttpContext has no server that would start the response.
    private sealed class Starting : HttpResponseFeature
    {
        private Func<Task> _start = () => Task.CompletedTask;

        public Task Start() => _start();

        public override void OnStarting(Func<object, Task> callback, object state) => _start = () => callback(state);
    }
}
