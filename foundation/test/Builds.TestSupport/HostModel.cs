namespace Builds.TestSupport;

/// <summary>
///     The host models a throwaway project can be.
/// </summary>
public enum HostModel
{
    /// <summary>
    ///     No host: a library, which has nothing to configure.
    /// </summary>
    None,

    /// <summary>
    ///     The generic host: an executable that references <c>Microsoft.Extensions.Hosting</c>.
    /// </summary>
    GenericHost,

    /// <summary>
    ///     ASP.NET Core: a <c>Microsoft.NET.Sdk.Web</c> project.
    /// </summary>
    AspNetCore,

    /// <summary>
    ///     Blazor WebAssembly.
    /// </summary>
    WebAssembly,
}

/// <summary>
///     The <c>Program.cs</c> of a throwaway project.
/// </summary>
public static class HostPrograms
{
    /// <summary>
    ///     The package of the health checks, which <see cref="Of" /> looks for.
    /// </summary>
    public const string HealthChecks = "Microsoft.Extensions.Diagnostics.HealthChecks";

    /// <summary>
    ///     The namespace of the generated <c>ConfigureDovetail</c> entry points, which the programs import.
    /// </summary>
    public const string RootNamespace = "Throwaway";

    /// <summary>
    ///     The program of a host model: it builds the host and writes whether health checks are registered.
    /// </summary>
    /// <param name="host">The host model.</param>
    /// <returns>The text of <c>Program.cs</c>.</returns>
    public static string Of(HostModel host) =>
        host switch
        {
            // a library has nothing to run
            HostModel.None => "public static class Library;",
            HostModel.GenericHost => ReportHealthChecks("Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder(args)"),
            HostModel.AspNetCore => ReportHealthChecks("Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(args)"),
            // a WebAssembly host cannot run on the machine the tests do, so its application is only built
            HostModel.WebAssembly => """System.Console.WriteLine("hello");""",
            _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
        };

    // The generated ConfigureDovetail entry point builds the host with the joints Dovetail discovered; whether LaunchPad.Hosting's health
    // check joint is among them is what the application reports. It looks the type up by name, as the application may not reference it.
    private static string ReportHealthChecks(string builder) => $$"""
        using {{RootNamespace}};

        var host = await {{builder}}.ConfigureDovetail();
        System.Console.WriteLine($"HealthChecks:{Registered(host.Services)}");

        static bool Registered(System.IServiceProvider services) =>
            System.Type.GetType("Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckService, Microsoft.Extensions.Diagnostics.HealthChecks") is { } service
         && services.GetService(service) is not null;
        """;
}
