using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Rocket.Surgery.LaunchPad.OpenApi.Joints;

/// <summary>
///     Registers OpenAPI document generation, with the LaunchPad schema and operation transformers on every document.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public sealed class OpenApiJoint : IServiceJoint
{
    /// <summary>
    ///     Registers the specified context.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="services">The service collection.</param>
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(context);

        services.AddEndpointsApiExplorer();
        // The default document (v1), and LaunchPad's transformers on every document: each audience and version of the generated operations
        // has its own (LaunchPadOpenApiDocumentsJoint).
        services.AddOpenApi();
        // The parameters of a type no JSON context declares, which would make the whole document answer 500.
        services.TryAddEnumerable(ServiceDescriptor.Transient<IApiDescriptionProvider, UndeclaredParameterProvider>());
        services.PostConfigure<HttpJsonOptions>(static options => options.SerializerOptions.TypeInfoResolverChain.Add(new UndeclaredParameterTypes()));
        services.PostConfigureAll<OpenApiOptions>(
            static options =>
            {
                // They share the type that takes the place of their own, so none of them has a schema of that name.
                var createSchemaReferenceId = options.CreateSchemaReferenceId;
                options.CreateSchemaReferenceId = type => UndeclaredParameterTypes.Describe(type) || IdempotencyKeySchemaFilter.Describes(type.Type) ? null : createSchemaReferenceId(type);
                // Last, after the transformer in which the application declares its security schemes.
                options.AddDocumentTransformer<SecurityRequirementFilter>();
            }
        );
        services.ConfigureAll<OpenApiOptions>(options =>
                                              {
                                                  // An operation's nested types (CreateRocket.Request) are named after their container: by their own name, every
                                                  // nested Request would be one Request schema, and a client generated from the document would send the wrong body.
                                                  options.CreateSchemaReferenceId = static type => type.Type is { DeclaringType: { } container, IsGenericType: false, }
                                                      ? container.Name + type.Type.Name
                                                      : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
                                                  options.AddSchemaTransformer<UndeclaredParameterFilter>();
                                                  options.AddSchemaTransformer<AssignedSchemaFilter>();
                                                  options.AddSchemaTransformer<IdempotencyKeySchemaFilter>();
                                                  options.AddSchemaTransformer<ProblemDetailsSchemaFilter>();
                                                  options.AddSchemaTransformer<FileSchemaFilter>();
                                                  options.AddOperationTransformer<PathParameterFilter>();
                                                  options.AddOperationTransformer<OperationIdFilter>();
                                                  options.AddDocumentTransformer<OperationIdFilter>();
                                                  options.AddOperationTransformer<LocationHeaderFilter>();
                                                  options.AddOperationTransformer<OperationMediaTypesFilter>();
                                                  options.AddOperationTransformer<ChallengeHeaderFilter>();
                                              }
        );
    }
}

