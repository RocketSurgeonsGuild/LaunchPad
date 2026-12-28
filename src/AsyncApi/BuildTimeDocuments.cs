using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;

using Bielu.AspNetCore.ApiDescriptions;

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
        // The documented way to tell this run from others:
        // https://learn.microsoft.com/aspnet/core/fundamentals/openapi/aspnetcore-openapi#customize-runtime-behavior-during-build-time-document-generation
        if (Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider") Load();
    }

    // In a method of its own, so that the assembly is not loaded in any other run.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Load() => RuntimeHelpers.RunModuleConstructor(typeof(IBuildTimeDocumentSource).Module.ModuleHandle);
}
