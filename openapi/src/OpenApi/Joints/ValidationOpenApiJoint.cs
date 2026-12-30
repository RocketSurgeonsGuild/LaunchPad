using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.OpenApi.Joints;

/// <summary>
///     Adds the <see cref="ValidationOpenApiSchemaTransformer" /> to every OpenAPI document, so the rules of LaunchPad's validators show
///     in the schemas.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     Runs after the <see cref="OpenApiJoint" />, which registers the OpenAPI document generation.
/// </remarks>
/// <seealso cref="IServiceJoint" />
/// <seealso cref="OpenApiJoint" />
[PublicAPI]
[DovetailExport]
[AfterJoint<OpenApiJoint>]
[DovetailCategory(DovetailCategory.Application)]
public sealed class ValidationOpenApiJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services) =>
        services.ConfigureAll<OpenApiOptions>(options => options.AddSchemaTransformer<ValidationOpenApiSchemaTransformer>());
}
