namespace Repository.Tests.Architecture;

/// <summary>
///     Something that is true of a package, whatever is added to it.
/// </summary>
/// <param name="Text">What the rule says. A test that fails shows it.</param>
internal sealed record PackageRule(string Text)
{
    /// <summary>What the package reaches neither itself nor through another package.</summary>
    public Func<string, bool> Forbids { get; init; } = static _ => false;

    /// <summary>What an application always gets with the package.</summary>
    public IReadOnlyList<string> Brings { get; init; } = [];

    /// <summary>All the package may reference itself, where the list is closed.</summary>
    public IReadOnlyList<string>? ReferencesOnly { get; init; }
}

/// <summary>
///     A package of the repository.
/// </summary>
/// <param name="Name">Its ID, which is the name of its project too.</param>
/// <param name="Area">The folder of its area (ADR-0023).</param>
/// <param name="Rules">What is true of it beside the rules of every package.</param>
internal sealed record LaunchPadPackage(string Name, string Area, params IReadOnlyList<PackageRule> Rules);

/// <summary>
///     Public types that are in another namespace than their package's.
/// </summary>
/// <param name="Package">The package.</param>
/// <param name="Name">The namespace, or the full name of the one type.</param>
/// <param name="Reason">Why.</param>
internal sealed record NamespaceException(string Package, string Name, string Reason);

/// <summary>
///     How the packages build on each other. A new package gets a line in <see cref="Packages" />, with its area and what an application that
///     references it must not get. Some rules hold for every package, or every one of an area, without a word there (<see cref="Of" />).
/// </summary>
internal static class PackageRules
{
    /// <summary>What the name of every package starts with.</summary>
    public const string LaunchPad = "Rocket.Surgery.LaunchPad";

    private const string Events = $"{LaunchPad}.Events";
    private const string Producers = $"{Events}.Producers";
    private const string Consumers = $"{Events}.Consumers";

    private const string WebFramework = "Microsoft.AspNetCore.App";

    private static readonly PackageRule NeitherDirection = new("what both directions of events share brings neither of them (ADR-0024)")
    {
        Forbids = static z => IsOrBelow(z, Producers) || IsOrBelow(z, Consumers),
        Brings = [Events],
    };

    private static readonly PackageRule Sends = new("what sends events brings the publisher (ADR-0024)") { Brings = [Events, Producers] };

    private static readonly PackageRule Receives = new("what receives events brings nothing that sends (ADR-0024)")
    {
        Forbids = static z => IsOrBelow(z, Producers),
        Brings = [Events, Consumers],
    };

    // Its row, the handler's changes and the events the handler publishes are one transaction, so the publisher comes with it.
    private static readonly PackageRule ReceivesInATransaction = new("the inbox brings the publisher and nothing else that sends (ADR-0024)")
    {
        Forbids = static z => IsOrBelow(z, Producers) && !IsPackage(z, Producers),
        Brings = [Events, Consumers],
    };

    private static readonly PackageRule Web = new("it is for ASP.NET Core applications") { Brings = [WebFramework] };

    private static readonly PackageRule RequestLogging = new("the request log of ASP.NET Core comes without another package") { Brings = ["Serilog.AspNetCore"] };

    /// <summary>
    ///     Every package, and Foundation's MSBuild task, which is in the package of Foundation.
    /// </summary>
    public static IReadOnlyList<LaunchPadPackage> Packages { get; } =
    [
        new($"{LaunchPad}.Foundation", "foundation"),
        new($"{LaunchPad}.Foundation.Tasks", "foundation", References("the MSBuild task runs in any build")),
        new($"{LaunchPad}.Analyzers", "foundation", References("an analyzer runs in any project")),
        new($"{LaunchPad}.Hosting", "foundation", References("the templates of Hosting bring nothing they use", "Joinery.Dovetail")),
        new($"{LaunchPad}.AspNetCore", "foundation", Web, RequestLogging),
        new($"{LaunchPad}.AspNetCore.Mvc", "foundation", Web),
        new($"{LaunchPad}.Authorization", "foundation"),
        new($"{LaunchPad}.Authorization.AspNetCore", "foundation", Web),
        new($"{LaunchPad}.NodaTime", "foundation", References("NodaTime is supported without the rest of LaunchPad", "Joinery.Dovetail", "Joinery.Dovetail.Serilog", "NodaTime")),
        new($"{LaunchPad}.Spatial", "foundation", References("spatial types are supported without the rest of LaunchPad", "Joinery.Dovetail", "Joinery.Dovetail.Serilog", "NetTopologySuite", "NetTopologySuite.IO.GeoJSON4STJ")),
        new($"{LaunchPad}.Primitives", "foundation", References("domain primitives depend on no other package but their own generator (ADR-0008)", $"{LaunchPad}.Primitives.Analyzers")),
        new($"{LaunchPad}.Primitives.Analyzers", "foundation", References("an analyzer runs in any project")),
        new($"{LaunchPad}.Validation.AspNetCore", "foundation", Web),
        new($"{LaunchPad}.Validation.Blazor", "foundation"),

        new(Events, "eventing", NeitherDirection),
        new($"{Events}.AsyncApi", "eventing", Web, NeitherDirection),
        new($"{Events}.AzureFunctions", "eventing", Sends),
        new($"{Events}.AzureServiceBus", "eventing", NeitherDirection),
        new($"{Events}.EntityFramework", "eventing", Sends),
        new(Producers, "eventing", Sends),
        new($"{Producers}.AzureServiceBus", "eventing", Sends, With($"{Events}.AzureServiceBus")),
        new($"{Producers}.EntityFramework", "eventing", Sends, With($"{Events}.EntityFramework")),
        new($"{Producers}.ServerSentEvents", "eventing", Web, Sends),
        new($"{Producers}.SignalR", "eventing", Web, Sends),
        new(Consumers, "eventing", Receives),
        new($"{Consumers}.AzureServiceBus", "eventing", Receives, With($"{Events}.AzureServiceBus")),
        new($"{Consumers}.AzureServiceBus.AzureFunctions", "eventing", Receives, With($"{Consumers}.AzureServiceBus")),
        new($"{Consumers}.EntityFramework", "eventing", ReceivesInATransaction, With($"{Events}.EntityFramework")),

        new($"{LaunchPad}.Grpc", "grpc", Web),
        new($"{LaunchPad}.Validation.Grpc", "grpc", Web),

        new($"{LaunchPad}.HotChocolate", "hotchocolate", Web),
        new($"{LaunchPad}.Authorization.HotChocolate", "hotchocolate", Web),
        new($"{LaunchPad}.NodaTime.HotChocolate", "hotchocolate"),
        new($"{LaunchPad}.NodaTime.StrawberryShake", "hotchocolate"),
        new($"{LaunchPad}.Spatial.StrawberryShake", "hotchocolate"),
        new($"{LaunchPad}.StrawberryShake", "hotchocolate"),
        new($"{LaunchPad}.Validation.HotChocolate", "hotchocolate", Web),

        new($"{LaunchPad}.OpenApi", "openapi", Web),
        new($"{LaunchPad}.Scalar", "openapi", Web, With($"{LaunchPad}.OpenApi")),

        // The SDKs add packages to a project and depend on none.
        .. new[] { "Sdk", "Sdk.BlazorWebAssembly", "Sdk.Console", "Sdk.Razor", "Sdk.Web", "Sdk.WebAssembly", "Sdk.WindowsDesktop", "Sdk.Worker" }
          .Select(static z => new LaunchPadPackage($"{LaunchPad}.{z}", "sdk", References("an SDK is resolved before any package"))),
    ];

    /// <summary>
    ///     The rules of a package: its own, and those of every package.
    /// </summary>
    /// <param name="package">The package.</param>
    /// <returns>The rules.</returns>
    public static IEnumerable<PackageRule> Of(LaunchPadPackage package) =>
    [
        new($"what is in {package.Area} builds on {( package.Area == "foundation" ? "no other area" : "no other area but foundation" )} (ADR-0023)")
        {
            Forbids = z => Packages.FirstOrDefault(other => IsPackage(z, other.Name)) is { } other && other.Area != package.Area && other.Area != "foundation",
        },
        .. package.Rules.Contains(Web) ? Array.Empty<PackageRule>() : [new("a worker doesn't get ASP.NET Core with it") { Forbids = static z => IsPackage(z, WebFramework) }],
        .. OpenApi.Contains(package.Name) ? Array.Empty<PackageRule>() : [new("OpenAPI documents come with their own package only (ADR-0025)") { Forbids = static z => IsOrBelow(z, "Microsoft.AspNetCore.OpenApi") }],
        .. package.Area == "eventing" ? EventRules(package.Name) : [],
        .. Technologies
          .Where(z => !package.Name.Contains(z.Named, StringComparison.Ordinal))
          .Select(z => new PackageRule($"{z.Technology} comes only with a package that has {z.Named} in its name (ADR-0002)") { Forbids = reached => IsOrBelow(reached, z.Technology) }),
        .. package.Rules,
    ];

    /// <summary>
    ///     The namespaces that are not those of their package's ID, or below it.
    /// </summary>
    public static IReadOnlyList<NamespaceException> NamespaceExceptions { get; } =
    [
        new(Producers, Events, "the packages of events without a technology share a namespace, so that code doesn't change when a type moves between them (ADR-0024)"),
        new(Consumers, Events, "the packages of events without a technology share a namespace, so that code doesn't change when a type moves between them (ADR-0024)"),
        new($"{LaunchPad}.Foundation", $"{LaunchPad}.Validation", "validation is part of Foundation and has no package of its own (ADR-0013)"),
        new(
            $"{LaunchPad}.AspNetCore",
            "Microsoft.Extensions.DependencyInjection.RocketSurgeryLaunchPadAspNetCoreValidatorsServiceCollectionExtensions",
            "the validation generator writes it, as it does for every assembly with validators, where an application finds what registers services"
        ),
    ];

    /// <summary>
    ///     Whether two names are those of one package, which NuGet compares without case.
    /// </summary>
    /// <param name="name">The one name.</param>
    /// <param name="other">The other.</param>
    /// <returns><see langword="true" /> if they are.</returns>
    public static bool IsPackage(string name, string other) => string.Equals(name, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Whether a package is <paramref name="parent" /> or one below it.
    /// </summary>
    /// <param name="name">The package.</param>
    /// <param name="parent">The package above it.</param>
    /// <returns><see langword="true" /> if it is.</returns>
    public static bool IsOrBelow(string name, string parent) => IsPackage(name, parent) || name.StartsWith($"{parent}.", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Whether a namespace or type is <paramref name="parent" /> or below it.
    /// </summary>
    /// <param name="name">The namespace or type.</param>
    /// <param name="parent">The namespace.</param>
    /// <returns><see langword="true" /> if it is.</returns>
    public static bool IsInNamespace(string name, string parent) => name == parent || name.StartsWith($"{parent}.", StringComparison.Ordinal);

    // An application gets what integrates a technology by a package of its own.
    private static readonly (string Technology, string Named)[] Technologies =
    [
        ("Azure.Messaging.ServiceBus", "AzureServiceBus"),
        ("Grpc.AspNetCore", "Grpc"),
        ("HotChocolate", "HotChocolate"),
        ("Microsoft.EntityFrameworkCore", "EntityFramework"),
        ("NetTopologySuite", "Spatial"),
        ("NodaTime", "NodaTime"),
        ("StrawberryShake", "StrawberryShake"),
    ];

    private static readonly string[] OpenApi = [$"{LaunchPad}.OpenApi", $"{LaunchPad}.Scalar"];

    // Of a package that is added later too.
    private static IEnumerable<PackageRule> EventRules(string package)
    {
        // Keryx's generators are a package of their own.
        if (!IsOrBelow(package, Consumers)) yield return new("only what receives events brings the mediator, or what receives (ADR-0024)") { Forbids = static z => IsOrBelow(z, "Keryx") || IsOrBelow(z, Consumers) };
        yield return new("a package of events brings no package for another technology (ADR-0024)") { Forbids = z => TechnologiesOf(z).Except(TechnologiesOf(package), StringComparer.OrdinalIgnoreCase).Any() };
    }

    // What the name of a package of events says beside the direction.
    private static IEnumerable<string> TechnologiesOf(string package) => IsOrBelow(package, Events) ? package[Events.Length..].Split('.', StringSplitOptions.RemoveEmptyEntries).Except(["Producers", "Consumers"]) : [];

    private static PackageRule With(string package) => new($"it is used with {package}") { Brings = [package] };

    private static PackageRule References(string why, params IReadOnlyList<string> packages) => new(why) { ReferencesOnly = packages };
}
