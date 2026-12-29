using System.Reflection;

namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

internal static class BuildTime
{
    /// <summary>
    ///     Whether a build runs the application to write its OpenAPI and AsyncAPI documents. Microsoft.Extensions.ApiDescription.Server starts
    ///     the application's hosted services for that, where there is no namespace and no settings.
    /// </summary>
    public static bool WritesDocuments => Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
}
