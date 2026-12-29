using Bielu.AspNetCore.AsyncApi.Extensions;
using Bielu.AspNetCore.AsyncApi.Services;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

/// <summary>
///     Registers the AsyncAPI documents of an application's event hosts.
/// </summary>
[PublicAPI]
public static class LaunchPadAsyncApiServiceCollectionExtensions
{
    /// <summary>
    ///     Adds an AsyncAPI document for each audience and version of the events the registered event hosts list, and tells the Scalar viewer
    ///     about each. <see cref="Joints.AsyncApiJoint" /> calls it; an application without Joints calls it after its hosts'
    ///     <c>Add{Host}()</c>, and maps the documents with <c>app.MapAsyncApi()</c>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         A document the application added already with <c>AddAsyncApi(name)</c> gets the events of that name too. Settings of a document
    ///         (its title, its servers) are the application's: <c>services.Configure&lt;AsyncApiOptions&gt;("internal", ...)</c>.
    ///     </para>
    ///     <para>Calling it again adds only the documents of the hosts registered since.</para>
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddLaunchPadAsyncApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var names = services.Where(static z => !z.IsKeyedService)
                            .Select(static z => z.ImplementationInstance)
                            .OfType<EventHostMetadata>()
                            .SelectMany(static z => z.Events)
                            .Select(static z => z.DocumentName)
                            // A version keeps its own case (v2-RC); Bielu's names, and routes, have none.
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .Order(StringComparer.Ordinal)
                            .ToArray();
        if (names.Length == 0 && BuildTimeDocuments.AreWritten) KeepingEveryService(services, BuildTimeDocuments.AddProvider);
        foreach (var name in names)
        {
            if (services.Any(z => !z.IsKeyedService && z.ImplementationInstance is EventDocument document && string.Equals(document.Name, name, StringComparison.OrdinalIgnoreCase))) continue;
            services.AddSingleton(new EventDocument(name));
            AddDocument(services, name.ToLowerInvariant());
            // An OpenAPI document of the same name is listed by its name alone.
            services.AddSingleton(new ApiDocument($"{name} events", $"/asyncapi/{name}.json"));
        }

        return services;
    }

    private static void AddDocument(IServiceCollection services, string name)
    {
        if (!services.Any(z => z.IsKeyedService && z.ServiceType == typeof(IAsyncApiDocumentProvider) && name.Equals(z.ServiceKey)))
        {
            // The events are listed, never scanned for: without this Bielu looks for its attributes in every assembly, through reflection.
            services.AddKeyedSingleton<IAsyncApiMetadataProvider, NoAsyncApiMetadata>(name);
            KeepingEveryService(services, z => z.AddAsyncApi(name));
        }

        services.Configure<AsyncApiOptions>(
            name,
            static options =>
            {
                // An application's own names win.
                if (options.CreateSchemaReferenceId == AsyncApiOptions.CreateDefaultSchemaReferenceId) options.CreateSchemaReferenceId = new SchemaNames().For;
                options.AddDocumentTransformer(new EventDocumentTransformer());
            }
        );
    }

    /// <summary>
    ///     Bielu replaces OpenAPI's document provider with a proxy of its own that writes both kinds of file when the build asks for them. The
    ///     proxy needs dynamic code, and <c>MapOpenApi()</c> asks for the provider on every request, so under native AOT each OpenAPI document
    ///     would answer 500. So what was removed is put back where it was, and what took its place is taken out, whether OpenAPI was registered
    ///     before or not. The build finds Bielu's own provider another way (<see cref="BuildTimeDocuments" />).
    /// </summary>
    /// <remarks>No type is named: OpenAPI's provider is internal to it.</remarks>
    private static void KeepingEveryService(IServiceCollection services, Action<IServiceCollection> add)
    {
        ServiceDescriptor[] before = [.. services];
        add(services);
        var kept = services.ToHashSet(ReferenceEqualityComparer.Instance);
        for (var index = 0; index < before.Length; index++)
        {
            var removed = before[index];
            if (kept.Contains(removed)) continue;
            foreach (var replacement in services.Where(z => !z.IsKeyedService && z.ServiceType == removed.ServiceType && !before.Contains(z)).ToArray())
            {
                services.Remove(replacement);
            }

            // Everything before it is in place already, so its old index is its index again.
            services.Insert(index, removed);
        }
    }

    // Says that a document of the name has been added.
    private sealed record EventDocument(string Name);
}
