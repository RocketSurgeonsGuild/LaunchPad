using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Showcase.Dashboard.Identity;

/// <summary>
///     The services of the Blazor session that is at work right now. A handler of <see cref="IHttpClientFactory" /> lives in a scope of its
///     own and sees none of a session's services, so it can't ask who is signed in. This is how Microsoft's documentation has it ask: the
///     session says which services are its own while it handles something, and whatever runs for it reads them here.
/// </summary>
internal sealed class CircuitServicesAccessor
{
    private static readonly AsyncLocal<IServiceProvider?> _services = new();

    /// <summary>The session's services, or <see langword="null" /> outside one.</summary>
    public IServiceProvider? Services
    {
        get => _services.Value;
        set => _services.Value = value;
    }
}

/// <summary>Tells <see cref="CircuitServicesAccessor" /> whose services these are, around everything a session does.</summary>
internal sealed class CircuitServicesHandler(IServiceProvider services, CircuitServicesAccessor accessor) : CircuitHandler
{
    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(Func<CircuitInboundActivityContext, Task> next) =>
        async context =>
        {
            accessor.Services = services;
            try
            {
                await next(context);
            }
            finally
            {
                accessor.Services = null;
            }
        };
}
