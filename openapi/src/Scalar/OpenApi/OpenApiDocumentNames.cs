using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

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
}
