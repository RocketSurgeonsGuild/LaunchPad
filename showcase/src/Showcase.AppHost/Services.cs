using Aspire.Hosting.Dotnet;

using CommunityToolkit.Aspire.Hosting.Floci;

/// <summary>How the AppHost adds the applications of the showcase.</summary>
internal static class Services
{
    /// <summary>
    ///     Adds the application in <c>src/{project}/{project}.csproj</c>, without its launch profile: Aspire chooses the ports, and the
    ///     application runs in the AppHost's environment. Aspire builds the project before it starts it.
    /// </summary>
    public static IResourceBuilder<DotnetProjectResource> AddService(this IDistributedApplicationBuilder builder, string name, string project, bool http = true)
    {
        var service = builder
                     .AddDotnetProject(name, $"../{project}/{project}.csproj", static options => options.ExcludeLaunchProfile = true)
                     .WithEnvironment("DOTNET_ENVIRONMENT", builder.Environment.EnvironmentName)
                     .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName)
                     .WithHttpsEndpoint();
        // gRPC needs HTTP/2, which a browser or a client gets only over HTTPS: the factory has no other endpoint.
        return http ? service.WithHttpEndpoint() : service;
    }

    /// <summary>Gives a service its database, the cache and Service Bus, and has it wait until each is ready.</summary>
    /// <param name="service">The service.</param>
    /// <param name="database">Its own database.</param>
    /// <param name="connectionName">The name the service asks for its connection string by.</param>
    /// <param name="cache">Valkey, for a service that caches.</param>
    /// <param name="serviceBus">Service Bus. It is ready once its topics and subscriptions are there.</param>
    public static IResourceBuilder<T> WithBackingServices<T>(
        this IResourceBuilder<T> service,
        IResourceBuilder<PostgresDatabaseResource> database,
        string connectionName,
        IResourceBuilder<ValkeyResource>? cache,
        IResourceBuilder<FlociAzureServiceBusResource> serviceBus
    ) where T : IResourceWithEnvironment, IResourceWithWaitSupport
    {
        service.WithReference(database, connectionName)
               .WaitFor(database)
                // LaunchPad's options for Service Bus: AzureServiceBusOptions.ConnectionString
               .WithEnvironment("AzureServiceBus__ConnectionString", serviceBus)
               .WaitFor(serviceBus);
        if (cache is not null) service.WithReference(cache, ShowcaseNames.Cache).WaitFor(cache);
        return service;
    }
}
