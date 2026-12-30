using Bunit;

using Microsoft.Extensions.DependencyInjection;

namespace Sample.BlazorWasm.Tests.Helpers;

/// <summary>
///     Renders the application's pages: bUnit's container holds what the application's joints register (the validators the forms use
///     among them), and the client of Sample.Minimal is the one given.
/// </summary>
internal static class PageContext
{
    public static async Task<BunitContext> Create(IRocketsClient client, CancellationToken cancellationToken)
    {
        var context = new BunitContext();
        await HandleTestHostBase.ApplyJoints(context.Services, cancellationToken);
        context.Services.AddSingleton(client);
        return context;
    }
}
