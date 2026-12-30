using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

/// <summary>
///     Takes OpenAPI out of an application without routing, such as a worker service that references a library with HTTP hosts. What describes
///     the operations needs the endpoints of a web application: without them a host that checks its services, as it does in development, isn't
///     built, and the build of an application that writes its documents fails on the OpenAPI ones.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public sealed class OpenApiWithoutEndpointsJoint : IServiceJoint
{
    /// <summary>
    ///     Runs after every joint that doesn't say when it runs, as each library with HTTP hosts registers its own documents, and before those
    ///     that run last.
    /// </summary>
    public int Priority => int.MaxValue - 1;

    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // The builder of a web application registers it before any joint runs, and an empty one the application adds routing to itself.
        if (services.Any(static z => z.ServiceType == typeof(EndpointDataSource))) return;

        // Most of the services of a document, what the build finds it by among them, are internal to their assembly, which this package doesn't
        // reference: the library may have OpenAPI without Rocket.Surgery.LaunchPad.OpenApi.
        foreach (var service in services.Where(
                                             static z => z.ServiceType.Assembly.GetName().Name == "Microsoft.AspNetCore.OpenApi"
                                              || z.ServiceType == typeof(IApiDescriptionProvider)
                                              || z.ServiceType == typeof(IApiDescriptionGroupCollectionProvider)
                                         )
                                        .ToArray())
        {
            services.Remove(service);
        }
    }
}
