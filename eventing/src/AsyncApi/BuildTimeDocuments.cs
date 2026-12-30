using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

using Bielu.AspNetCore.ApiDescriptions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

/// <summary>
///     Lets the build write the AsyncAPI documents beside the OpenAPI ones (<c>Microsoft.Extensions.ApiDescription.Server</c>).
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class BuildTimeDocuments
{
    private const string ApplicationName = "DOTNET_APPLICATIONNAME";

    // The first host the application builds, which is the one the build's tool asks for the documents.
    private static object? _host;

    /// <summary>
    ///     Called by the module initializer this package writes into an application, before anything else runs. While the build writes the
    ///     documents, it loads the assembly whose document provider knows both kinds; in every other run it does nothing.
    /// </summary>
    /// <remarks>
    ///     The build's tool runs the application and asks the first loaded assembly that has a document provider for the documents. That order,
    ///     the one of <see cref="AppDomain.GetAssemblies" />, is documented nowhere. Were it to change, the build would write the OpenAPI
    ///     documents only.
    /// </remarks>
    /// <param name="application">The application's assembly.</param>
    public static void Initialize(Assembly application)
    {
        ArgumentNullException.ThrowIfNull(application);
        if (!DocumentBuild.IsRunning) return;

        Load();
        DiagnosticListener.AllListeners.Subscribe(new FirstHost());
        // The documents have the application's name in their titles. A host takes it from the program that runs, which is the build's tool now,
        // unless it is told: here, for a builder that isn't given the arguments the tool passes the name in.
        if (Environment.GetEnvironmentVariable(ApplicationName) is not { Length: > 0 }) Environment.SetEnvironmentVariable(ApplicationName, application.GetName().Name);
    }

    /// <summary>
    ///     Registers the document provider the build asks, for an application that has no AsyncAPI document: without it the build fails, and
    ///     writes no OpenAPI document either.
    /// </summary>
    /// <param name="services">The service collection.</param>
    internal static void AddProvider(IServiceCollection services) => services.AddBuildTimeDocumentSource<NoDocuments>();

    /// <summary>
    ///     Whether the build's tool asks this host for the documents. A program may build others, whose end would be the end of this one.
    /// </summary>
    /// <param name="host">The host.</param>
    internal static bool AreAskedOf(IHost host) => ReferenceEquals(host, _host);

    // In a method of its own, so that the assembly is not loaded in any other run.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Load() => RuntimeHelpers.RunModuleConstructor(typeof(IBuildTimeDocumentSource).Module.ModuleHandle);

    // Learns of the host the way the tool does: from what .NET's hosts say when they are built.
    private sealed class FirstHost : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>
    {
        public void OnNext(DiagnosticListener value)
        {
            if (value.Name == "Microsoft.Extensions.Hosting") value.Subscribe(this);
        }

        public void OnNext(KeyValuePair<string, object?> value)
        {
            if (value.Key == "HostBuilt") Interlocked.CompareExchange(ref _host, value.Value, null);
        }

        public void OnCompleted() { }
        public void OnError(Exception error) { }
    }

    private sealed class NoDocuments : IBuildTimeDocumentSource
    {
        public string Kind => "LaunchPad";
        public string NamePrefix => "launchpad-";
        public int Order => 0;
        public IEnumerable<BuildTimeDocument> GetDocuments() => [];
        public Task GenerateAsync(string documentName, TextWriter writer) => throw new InvalidOperationException($"There is no document '{documentName}'.");
    }
}
