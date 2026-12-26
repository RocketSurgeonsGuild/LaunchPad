using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Joints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.AspNetCore.Joints;

namespace Scalar.Tests.Contributor;

/// <summary>
///     Serves documents that are not OpenAPI documents, one of them with the name of an OpenAPI document, and adds them to the Scalar viewer.
/// </summary>
/// <remarks>
///     Runs before the <see cref="OpenApiJoint" />, so its documents are registered before any OpenAPI document of a joint.
/// </remarks>
[DovetailExport]
[BeforeJoint<OpenApiJoint>]
[DovetailCategory(DovetailCategory.Application)]
public class EventDocumentsJoint : IServiceJoint, IHostCreatedJoint<WebApplication>
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        services.AddSingleton(new ApiDocument("internal events", "/asyncapi/internal.json"));
        services.AddSingleton(new ApiDocument("public-v2 events", "/asyncapi/public-v2.json"));
    }

    /// <inheritdoc />
    public void Register(IDovetailContext context, WebApplication host) =>
        host
           .MapGet(
                "/asyncapi/{documentName}.json",
                static (string documentName) => TypedResults.Text(
                    $$"""{ "asyncapi": "3.1.0", "info": { "title": "{{documentName}}", "version": "1.0.0" }, "channels": {}, "operations": {} }""",
                    "application/json"
                )
            )
           .ExcludeFromDescription();
}
