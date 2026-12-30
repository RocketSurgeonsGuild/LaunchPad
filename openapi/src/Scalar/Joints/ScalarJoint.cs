using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.OpenApi.Joints;

using Scalar.AspNetCore;

namespace Rocket.Surgery.LaunchPad.Scalar.Joints;

/// <summary>
///     Serves the application's OpenAPI documents at <c>/openapi/{documentName}.json</c> and the Scalar viewer at <c>/scalar</c>, in every
///     environment, with every document in the viewer: the <c>v1</c> document and one for each audience and version of the operations
///     (<c>LaunchPadOpenApiDocumentsJoint</c>), then each <see cref="ApiDocument" /> another package or the application registered.
///     Implements the <see cref="IServiceJoint" /> and the <see cref="IHostCreatedJoint{T}" />
/// </summary>
/// <remarks>
///     <para>Runs after the <see cref="OpenApiJoint" />, which registers the OpenAPI document generation.</para>
///     <para>
///         An application that maps the documents itself (<c>app.MapOpenApi()</c>) keeps its own mapping: the joint maps them after the
///         application's endpoints, so they don't conflict. An application that doesn't want its documents published leaves this package out
///         (<c>LaunchPadEnableScalar=false</c>) and maps the documents it chooses.
///     </para>
///     <para>
///         The viewer opens the first document it lists, so the OpenAPI documents come first whatever order the joints ran in,
///         and of those the ones that have an endpoint.
///     </para>
/// </remarks>
/// <seealso cref="IServiceJoint" />
/// <seealso cref="OpenApiJoint" />
[PublicAPI]
[DovetailExport]
[AfterJoint<OpenApiJoint>]
[DovetailCategory(DovetailCategory.Application)]
public sealed class ScalarJoint : IServiceJoint, IHostCreatedJoint<WebApplication>
{
    /// <summary>
    ///     The order of the endpoints the joint maps: after the application's own, which have the order 0, so an application's own
    ///     <c>MapOpenApi()</c> is the one that answers.
    /// </summary>
    private const int EndpointOrder = 1;

    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton(new OpenApiDocumentNames(services));
    }

    /// <inheritdoc />
    public void Register(IDovetailContext context, WebApplication host)
    {
        ArgumentNullException.ThrowIfNull(host);
        host.MapOpenApi().WithOrder(EndpointOrder);
        host
           .MapScalarApiReference(
                static (options, httpContext) =>
                {
                    options.AddDocuments(httpContext.RequestServices.GetRequiredService<OpenApiDocumentNames>().InViewer(httpContext.RequestServices));
                    options.AddDocuments(
                        httpContext.RequestServices.GetServices<ApiDocument>().Select(static document => new ScalarDocument(document.Title, RoutePattern: document.Url))
                    );
                }
            )
           .WithOrder(EndpointOrder);
    }
}
