using Bielu.AspNetCore.AsyncApi.Extensions;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;
using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

/// <summary>
///     Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at
///     <c>/asyncapi/{documentName}.json</c>, and lists them in the viewer of <c>Rocket.Surgery.LaunchPad.Scalar</c> as
///     <c>{documentName} events</c>.
///     Implements the <see cref="IServiceJoint" /> and the <see cref="IHostCreatedJoint{T}" />
/// </summary>
/// <remarks>
///     <para>
///         The documents are those of the <see cref="EventHostMetadata" /> registered when the joint runs, so it runs last: a Joint that
///         registers an event host has run by then. An application without Joints calls <c>AddLaunchPadAsyncApi()</c> after its hosts'
///         <c>Add{Host}()</c>.
///     </para>
///     <para>
///         An application that maps the documents itself (<c>app.MapAsyncApi()</c>) keeps its own mapping: the joint maps them after the
///         application's endpoints.
///     </para>
/// </remarks>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public class AsyncApiJoint : IServiceJoint, IHostCreatedJoint<WebApplication>
{
    /// <summary>The order of the endpoint the joint maps: after the application's own, which have the order 0.</summary>
    private const int EndpointOrder = 1;

    /// <summary>Runs after every joint that doesn't say when it runs.</summary>
    public int Priority => int.MaxValue;

    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);
        services.AddLaunchPadAsyncApi();
        if (!services.Any(static z => z.ServiceType == typeof(EndpointDataSource))) RemoveOpenApi(services);
    }

    /// <inheritdoc />
    public void Register(IDovetailContext context, WebApplication host)
    {
        ArgumentNullException.ThrowIfNull(host);
        // An application whose hosts list no event has no document, and none of the services the endpoint needs.
        if (host.Services.GetServices<EventHostMetadata>().Any(static z => z.Events.Count > 0)) host.MapAsyncApi().WithOrder(EndpointOrder);
    }

    /// <summary>
    ///     Takes OpenAPI out of an application without routing, such as a worker service, which gets <see cref="OpenApiJoint" /> with this
    ///     package. What lists the operations needs the endpoints of a web application: without them the host isn't built where it checks its
    ///     services, as it does in development, and the build can't write the OpenAPI document.
    /// </summary>
    private static void RemoveOpenApi(IServiceCollection services)
    {
        // Named by their assemblies: what lists the endpoints, and what the build finds a document by, are internal to theirs.
        var explorer = typeof(ApiDescriptionGroupCollectionProvider).Assembly;
        var openApi = typeof(OpenApiOptions).Assembly;
        foreach (var service in services.Where(z => z.ServiceType.Assembly == openApi || ( !z.IsKeyedService && z.ImplementationType?.Assembly == explorer )).ToArray())
        {
            services.Remove(service);
        }
    }
}
