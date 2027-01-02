using Microsoft.Build.Utilities.ProjectCreation;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     The templates LaunchPad's packages write into an application, and the code its generators write there, are compiled with the global
///     usings of that application, so they can count on none. One ASP.NET Core application has a mediator, every kind of API host and event
///     host, validation, idempotency keys, an outbox and domain primitives, from packed packages, and is built without the implicit usings of
///     the .NET SDK and with them. The other tests of this project and of the Hosting tests, whose applications don't set
///     <c>ImplicitUsings</c>, cover the templates it doesn't get (Serilog, Blazor and OpenTelemetry).
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkImplicitUsingsTests(string targetFramework)
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    [Arguments("disable")]
    [Arguments("enable")]
    public async Task Should_Build_What_LaunchPad_Writes_Into_An_Application(string implicitUsings)
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var application = HostModelShape.Project(HostModel.AspNetCore, targetFramework).Property("ImplicitUsings", implicitUsings);
        foreach (var package in new[] { "Events.Producers.ServerSentEvents", "Events.Producers.SignalR", "Primitives" })
        {
            application.ItemPackageReference($"Rocket.Surgery.LaunchPad.{package}", packed.Version);
        }

        foreach (var package in ThirdPartyPackages)
        {
            application.ItemPackageReference(package, Repository.PackageVersion(package, targetFramework));
        }

        tree.AddProject("app", HostModel.AspNetCore, application);
        // With implicit usings HotChocolate adds one of its own namespace, whose Path is then another than System.IO's in what Dovetail writes
        // (DovetailConfigurationSchemaEndpointExtensions), as in sample/Sample.Graphql.
        tree.AddFile("Directory.Build.targets", ProjectCreator.Create().ItemRemove("Using", "HotChocolate"));
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), App, Cancellation);
        // Not in the other application, where what LaunchPad writes would find this one instead of failing to compile.
        if (implicitUsings == "enable") await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Extensions.cs"), OwnExtensions, Cancellation);

        await tree.Build("app", Cancellation);
        var written = Directory
                     .GetFiles(Path.Combine(tree.Directory, "app", "obj"), "LaunchPad*.LaunchPad*.g.cs", SearchOption.AllDirectories)
                     .Select(file => Path.GetFileName(file).Split('.')[1])
                     .ToArray();
        var output = await tree.Run("app", Cancellation);

        foreach (var template in Templates) await written.Should().Contain(template);
        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            Falcon, Merlin
            ValidationFailedException: Prefix NotEmpty
            UnprocessableEntity
            the same launch: True
            """
        );
    }

    // What the SDK adds LaunchPad's packages for, and what a template asks for.
    private static readonly string[] ThirdPartyPackages =
    [
        "Asp.Versioning.Http",
        "Azure.Messaging.ServiceBus",
        "Grpc.AspNetCore",
        "HotChocolate.AspNetCore",
        "HotChocolate.Data",
        "Keryx",
        "Microsoft.Extensions.Caching.Hybrid",
        "Npgsql.EntityFrameworkCore.PostgreSQL",
        "protobuf-net.Grpc.AspNetCore",
        "protobuf-net.Grpc.Reflection",
    ];

    // The templates the application is there for: without one of them the test would prove nothing about it.
    private static readonly string[] Templates =
    [
        "LaunchPadApiVersioningJoint",
        "LaunchPadAsyncApiModuleInitializer",
        "LaunchPadEventHostsJoint",
        "LaunchPadEventsInstrumentationJoint",
        "LaunchPadHybridCacheIdempotencyStore",
        "LaunchPadIdempotencyBehavior",
        "LaunchPadIdempotencyStoreCheckJoint",
        "LaunchPadIdempotentRequestsJoint",
        "LaunchPadInboxBehavior",
        "LaunchPadJointDbContextOptionsBuilder",
        "LaunchPadKeryxJoint",
        "LaunchPadNotificationValidatorBehavior",
        "LaunchPadOpenApiDocumentsJoint",
        "LaunchPadPrimitives",
        "LaunchPadPrimitivesAsyncApiJoint",
        "LaunchPadPrimitivesEntityFrameworkJoint",
        "LaunchPadPrimitivesHotChocolateFilteringJoint",
        "LaunchPadPrimitivesHotChocolateJoint",
        "LaunchPadPrimitivesInstrumentationJoint",
        "LaunchPadPrimitivesJsonJoint",
        "LaunchPadPrimitivesOpenApiJoint",
        "LaunchPadPrimitivesRouteView",
        "LaunchPadValidationResultsJoint",
        "LaunchPadValidatorBehavior",
        "LaunchPadValidatorsJoint",
    ];

    // A type of the application's own comes before those of a global using, so what LaunchPad writes can't call an extension method as one.
    private const string OwnExtensions = """
        using System;
        using System.Collections.Generic;

        public static class TaskAsyncEnumerableExtensions
        {
            public static IAsyncEnumerable<T> ConfigureAwait<T>(this IAsyncEnumerable<T> source, bool continueOnCapturedContext) =>
                throw new InvalidOperationException("LaunchPad called the application's own extension method.");
        }
        """;

    // The application names what it uses, so it compiles without global usings. Nothing is sent or stored: it only says that the
    // host starts and what the behaviors do.
    private const string App = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;
        using System.Runtime.Serialization;
        using System.Text.Json.Serialization;
        using System.Threading;
        using System.Threading.Tasks;
        using Keryx;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.HotChocolate;
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;
        using Throwaway;

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.AddDbContext<RocketContext>(options => options.UseNpgsql("Host=nowhere.invalid"));
        builder.Services.AddJsonTypeInfoResolver(AppJson.Default);
        builder.Services.AddSingleton<IIdempotencyScope, NobodySignsIn>();
        await using var app = await builder.ConfigureDovetail();
        await using var scope = app.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        Console.WriteLine(string.Join(", ", await sender.Stream(new ListRockets.Request("rockets")).Select(rocket => rocket.Name).ToListAsync()));
        try
        {
            await sender.Stream(new ListRockets.Request("")).ToListAsync();
        }
        catch (ValidationFailedException exception)
        {
            Console.WriteLine($"{nameof(ValidationFailedException)}: {string.Join(", ", exception.Result.Failures.Select(failure => $"{failure.Path} {failure.Code}"))}");
        }

        Console.WriteLine((await sender.Send(new LaunchRocket.Request("", null))).Value!.GetType().Name);
        var launch = await sender.Send(new LaunchRocket.Request("Falcon", "key"));
        Console.WriteLine($"the same launch: {Equals(launch.Value, (await sender.Send(new LaunchRocket.Request("Falcon", "key"))).Value)}");

        namespace Throwaway
        {
            // The requests are sent outside an HTTP request, where LaunchPad's own scope can't tell who it is.
            public sealed class NobodySignsIn : IIdempotencyScope
            {
                public IdempotencyCaller GetCaller() => IdempotencyCaller.Anonymous;
            }

            [Rocket.Surgery.LaunchPad.Primitives.StrongId<Guid>]
            public readonly partial record struct PadId;

            [Rocket.Surgery.LaunchPad.Primitives.StringPrimitive, Rocket.Surgery.LaunchPad.Primitives.MaxLength(40), Rocket.Surgery.LaunchPad.Primitives.Trim]
            public sealed partial record PadName;

            public sealed class Pad
            {
                public PadId Id { get; init; }
                public required PadName Name { get; init; }
            }

            public sealed class RocketContext(DbContextOptions<RocketContext> options) : DbContext(options)
            {
                public DbSet<Pad> Pads => Set<Pad>();
            }

            [DataContract]
            public sealed record RocketModel([property: DataMember(Order = 1)] Guid Id, [property: DataMember(Order = 2)] string Name);

            public static partial class ListRockets
            {
                [Validate]
                [DataContract]
                public sealed record Request([property: DataMember(Order = 1), NotEmpty] string Prefix) : IStreamRequest<RocketModel>;

                private static async IAsyncEnumerable<RocketModel> Handle(Request request, [EnumeratorCancellation] CancellationToken cancellationToken)
                {
                    foreach (var name in new[] { "Falcon", "Merlin" })
                    {
                        await Task.Yield();
                        yield return new(Guid.Empty, name);
                    }
                }
            }

            public static partial class LaunchRocket
            {
                [Validate]
                [DataContract]
                public sealed record Request(
                    [property: DataMember(Order = 1), NotEmpty] string Name,
                    [property: DataMember(Order = 2), IdempotencyKey] string? Key
                ) : IRequest<Result>;

                public readonly union Result(RocketModel, NotFound, UnprocessableEntity, Conflict);

                private static Result Handle(Request request) => new RocketModel(Guid.NewGuid(), request.Name);
            }

            public static partial class DeleteRocket
            {
                [Validate]
                [DataContract]
                public sealed record Request([property: DataMember(Order = 1)] Guid Id, [property: DataMember(Order = 2), NotEmpty] string Reason) : IRequest;

                private static ValueTask Handle(Request request) => default;
            }

            public static partial class EditRocket
            {
                [DataContract]
                public sealed record Request([property: DataMember(Order = 1)] Guid Id, [property: DataMember(Order = 2)] string Name) : IRequest<RocketModel>;

                private static ValueTask<RocketModel> Handle(Request request) => new(new RocketModel(request.Id, request.Name));
            }

            public static partial class PatchRocket
            {
                [DataContract]
                public sealed partial record Request([property: DataMember(Order = 1)] Guid Id) : IRequest<RocketModel>, IPropertyTracking<EditRocket.Request>;

                public sealed partial class Handler(ISender sender)
                {
                    private ValueTask<RocketModel> Handle(Request request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);

                    private partial ValueTask<EditRocket.Request> GetRequest(Request request, CancellationToken cancellationToken) =>
                        new(new EditRocket.Request(request.Id, "Falcon"));
                }
            }

            [Operation<ListRockets.Request>]
            [Operation<LaunchRocket.Request>]
            [Operation<EditRocket.Request>]
            [Operation<PatchRocket.Request>]
            [Operation<DeleteRocket.Request>]
            public static partial class RocketsEndpoints;

            [OperationHost(RoutePrefix = "mvc")]
            [Operation<ListRockets.Request>]
            [Operation<LaunchRocket.Request>]
            [Operation<EditRocket.Request>]
            [Operation<PatchRocket.Request>]
            [Operation<DeleteRocket.Request>]
            public partial class RocketsController;

            [Operation<ListRockets.Request>]
            [Operation<LaunchRocket.Request>]
            [Operation<EditRocket.Request>]
            [Operation<DeleteRocket.Request>]
            public partial class RocketsService;

            [Operation<LaunchRocket.Request>]
            [Operation<EditRocket.Request>]
            [Operation<PatchRocket.Request>(Input = typeof(PatchRocketInput))]
            [Operation<DeleteRocket.Request>]
            public partial class RocketsMutations;

            /// <summary>What a GraphQL client sends to patch a rocket.</summary>
            public sealed partial record PatchRocketInput : IOptionalTracking<PatchRocket.Request>
            {
                public Guid Id { get; init; }
            }

            /// <summary>A form edits a planet with a view model, and a moon has the members and rules of its planet.</summary>
            [Validate]
            public sealed partial record Planet([property: NotEmpty, MaxLength(10)] string Name, [property: GreaterThanOrEqualTo(0)] int Moons);

            [Mutable<Planet>]
            public sealed partial class PlanetModel;

            [Validate]
            public sealed partial class Orbit
            {
                [NotEmpty]
                public string? Around { get; set; }
            }

            [InheritFrom<Orbit>]
            [Validate]
            public sealed partial class Moon
            {
                public string? Name { get; set; }

                [ValidateNested]
                public Orbit? Second { get; set; }

                private static void Validate(IValidationBuilder<Moon> v) =>
                    v.Ensure(x => x.Name).MustAsync(static async (name, cancellationToken) => await Task.FromResult(name != "nothing"));
            }

            public enum PadKind { Land, Sea }

            [Event]
            public sealed partial record PadCleaned(string Pad, PadKind Kind);

            [Validate]
            public sealed record PadClosed([property: NotEmpty] string Pad) : INotification;

            public sealed partial class PadClosedHandler
            {
                private ValueTask Handle(PadClosed notification) => default;
            }

            [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
            [Sends<PadCleaned>]
            public static partial class PadEvents;

            [EventHost(EventTransport.SignalR, AllowAnonymous = true)]
            [Sends<PadCleaned>]
            public static partial class PadUpdates;

            [EventHost(EventTransport.AzureServiceBus)]
            [Sends<PadCleaned>]
            public static partial class PadMessages;

            // The context LaunchPad writes has the types of referenced libraries only.
            [JsonSerializable(typeof(RocketModel))]
            [JsonSerializable(typeof(LaunchRocket.Request), TypeInfoPropertyName = "LaunchRocketRequest")]
            [JsonSerializable(typeof(EditRocket.Request), TypeInfoPropertyName = "EditRocketRequest")]
            [JsonSerializable(typeof(PatchRocket.Request), TypeInfoPropertyName = "PatchRocketRequest")]
            [JsonSerializable(typeof(PadCleaned))]
            internal sealed partial class AppJson : JsonSerializerContext;
        }
        """;
}
