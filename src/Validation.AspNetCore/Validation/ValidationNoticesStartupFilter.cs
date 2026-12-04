using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.AspNetCore.Validation;

/// <summary>
///     Sends the warnings and information the validators of a request gathered (<see cref="ValidationNotices" />) with its response, in
///     the <see cref="HeaderName" /> header: a JSON array of failures, as <see cref="ValidationJson" /> writes them.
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
                var notices = ValidationNotices.Current ?? ValidationNotices.Begin();
                context.Response.OnStarting(
                    static state =>
                    {
                        var (context, notices) = ((HttpContext, ValidationNotices))state;
                        if (!notices.IsEmpty) context.Response.Headers[HeaderName] = ValidationJson.ToText(notices.ToList());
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
