using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.AspNetCore;

/// <summary>
///     Sends the warnings and information the validators of a request gathered (<see cref="ValidationNotices" />) with its response, in
///     the <see cref="HeaderName" /> header: a JSON array of failures, as <see cref="ValidationJson" /> writes them, of no more than
///     <see cref="ValidationLimits.MaxNoticesSize" />.
/// </summary>
internal sealed class ValidationNoticesStartupFilter : IStartupFilter
{
    /// <summary>The response header the notices are sent in.</summary>
    public const string HeaderName = "Validation-Notices";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(
            static async (context, next) =>
            {
                var notices = ValidationNotices.Current ?? ValidationNotices.Begin(context.RequestServices.GetService<IOptions<ValidationLimits>>()?.Value);
                context.Response.OnStarting(
                    static state =>
                    {
                        var (context, notices) = ((HttpContext, ValidationNotices))state;
                        // The request can go on for as long as its connection, as a SignalR hub's does.
                        var sent = notices.Complete();
                        if (sent.Count > 0) context.Response.Headers[HeaderName] = ValidationJson.ToText(sent, notices.Limits);
                        return Task.CompletedTask;
                    },
                    (context, notices)
                );
                await next(context).ConfigureAwait(false);
            }
        );
        next(app);
    };
}
