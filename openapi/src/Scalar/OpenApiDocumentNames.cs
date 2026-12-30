using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Scalar;

/// <summary>
///     The names of the application's OpenAPI documents, in the order they were registered.
/// </summary>
/// <remarks>
///     <para>
///         <c>AddOpenApi(name)</c> configures the <see cref="OpenApiOptions" /> of its document by name, and that named configuration is the
///         only public trace a document leaves in the services: ASP.NET Core registers its document services for any key.
///     </para>
///     <para>
///         The names are read from the service collection the first time they're asked for, once the application is built, so they include
///         every document whoever registered it, the application before <c>ConfigureDovetail()</c> as well as the joints.
///     </para>
/// </remarks>
internal sealed class OpenApiDocumentNames(IServiceCollection services)
{
    private readonly Lazy<string[]> _names = new(
        () => [
            .. services
              .Select(service => service.IsKeyedService ? null : service.ImplementationInstance)
              .OfType<ConfigureNamedOptions<OpenApiOptions>>()
              .Select(configure => configure.Name)
              .OfType<string>()
              .Where(name => name.Length > 0)
              .Distinct(StringComparer.Ordinal),
        ]
    );

    public IReadOnlyList<string> Names => _names.Value;

    /// <summary>
    ///     The names in the order the viewer lists them. It opens the first, so the documents no endpoint is in come last: that is the
    ///     default one where every operation is a generated one, which has the document of its audience and version.
    /// </summary>
    /// <param name="services">The services of the running application.</param>
    public IReadOnlyList<string> InViewer(IServiceProvider services)
    {
        var endpoints = services.GetRequiredService<IApiDescriptionGroupCollectionProvider>().ApiDescriptionGroups.Items.SelectMany(static group => group.Items).ToArray();
        var options = services.GetRequiredService<IOptionsMonitor<OpenApiOptions>>();
        return [.. Names.OrderBy(name => endpoints.Any(options.Get(name).ShouldInclude) ? 0 : 1)];
    }
}
