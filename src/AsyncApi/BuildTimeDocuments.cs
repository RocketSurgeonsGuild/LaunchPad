using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;

using Bielu.AspNetCore.ApiDescriptions;

using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

/// <summary>
///     Lets the build write the AsyncAPI documents beside the OpenAPI ones (<c>Microsoft.Extensions.ApiDescription.Server</c>).
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class BuildTimeDocuments
{
    /// <summary>
    ///     Called by the module initializer this package writes into an application, before anything else runs. While the build writes the
    ///     documents, it loads the assembly whose document provider knows both kinds; in every other run it does nothing.
    /// </summary>
    /// <remarks>
    ///     The build's tool runs the application and asks the first loaded assembly that has a document provider for the documents. That order,
    ///     the one of <see cref="AppDomain.GetAssemblies" />, is documented nowhere. Were it to change, the build would write the OpenAPI
    ///     documents only.
    /// </remarks>
    public static void Initialize()
    {
        if (AreWritten) Load();
    }

    // The documented way to tell this run from others:
    // https://learn.microsoft.com/aspnet/core/fundamentals/openapi/aspnetcore-openapi#customize-runtime-behavior-during-build-time-document-generation
    internal static bool AreWritten => Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    /// <summary>
    ///     Registers the document provider the build asks, for an application that has no AsyncAPI document: without it the build fails, and
    ///     writes no OpenAPI document either.
    /// </summary>
    /// <param name="services">The service collection.</param>
    internal static void AddProvider(IServiceCollection services) => services.AddBuildTimeDocumentSource<NoDocuments>();

    // In a method of its own, so that the assembly is not loaded in any other run.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Load() => RuntimeHelpers.RunModuleConstructor(typeof(IBuildTimeDocumentSource).Module.ModuleHandle);

    private sealed class NoDocuments : IBuildTimeDocumentSource
    {
        public string Kind => "LaunchPad";
        public string NamePrefix => "launchpad-";
        public int Order => 0;
        public IEnumerable<BuildTimeDocument> GetDocuments() => [];
        public Task GenerateAsync(string documentName, TextWriter writer) => throw new InvalidOperationException($"There is no document '{documentName}'.");
    }
}
