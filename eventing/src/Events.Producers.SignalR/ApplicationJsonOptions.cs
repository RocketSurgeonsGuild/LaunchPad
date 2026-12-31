using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

/// <summary>
///     Gives SignalR's JSON options the contexts and converters of the application's HTTP JSON options, after its own. SignalR's options start
///     without a resolver, which means JSON reflection in a JIT application: with these there is only what the HTTP JSON options have (ADR 0007).
/// </summary>
/// <remarks>They are the options of every hub, so an application's own hubs write their types with the same contexts.</remarks>
internal sealed class ApplicationJsonOptions(IOptions<HttpJsonOptions> http) : IPostConfigureOptions<JsonHubProtocolOptions>
{
    public void PostConfigure(string? name, JsonHubProtocolOptions options)
    {
        // An application can have set options that are shared or in use already.
        if (options.PayloadSerializerOptions.IsReadOnly) options.PayloadSerializerOptions = new(options.PayloadSerializerOptions);
        var json = options.PayloadSerializerOptions;
        Append(json.TypeInfoResolverChain, http.Value.SerializerOptions.TypeInfoResolverChain);
        Append(json.TypeInfoResolverChain, [EventsJsonContext.Default]);
        Append(json.Converters, http.Value.SerializerOptions.Converters);
    }

    private static void Append<T>(IList<T> to, IEnumerable<T> items)
    {
        foreach (var item in items)
        {
            if (!to.Contains(item)) to.Add(item);
        }
    }
}
