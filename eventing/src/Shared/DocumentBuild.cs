using System.Reflection;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Tells a build that runs the application to write its OpenAPI and AsyncAPI documents (<c>Microsoft.Extensions.ApiDescription.Server</c>)
///     from the application itself.
/// </summary>
/// <remarks>
///     <para>
///         That build runs the application's code where there is no database, no broker and no settings of either. Nothing LaunchPad starts for
///         events runs then, and a worker service isn't started at all. A web application is, with its hosted services: one that can't do
///         without what the build doesn't have asks for the tool's name first, as Microsoft documents.
///     </para>
///     <para>
///         Nothing else decides it, as an application taken for its build would receive and send nothing. The answer is the program the process
///         was started with, which no setting, environment variable or argument changes: Microsoft's tool, by its name and the key it is signed
///         with. An application that starts itself is that program, whatever it is called.
///     </para>
///     <para>
///         A package that asks compiles this file, so that none needs the internals of another for it.
///     </para>
/// </remarks>
internal static class DocumentBuild
{
    private const string Tool = "GetDocument.Insider";

    // Of the key Microsoft signs ASP.NET Core and its tools with.
    private const string ToolKey = "adb9793829ddae60";

    /// <summary>
    ///     Whether this process is a build that writes the application's documents.
    /// </summary>
    public static bool IsRunning { get; } = IsTool(Assembly.GetEntryAssembly()?.GetName());

    // The name alone is what Microsoft documents:
    // https://learn.microsoft.com/aspnet/core/fundamentals/openapi/aspnetcore-openapi#customize-runtime-behavior-during-build-time-document-generation
    internal static bool IsTool(AssemblyName? program) =>
        program is { Name: Tool } && program.GetPublicKeyToken() is { } key && Convert.ToHexString(key).Equals(ToolKey, StringComparison.OrdinalIgnoreCase);
}
