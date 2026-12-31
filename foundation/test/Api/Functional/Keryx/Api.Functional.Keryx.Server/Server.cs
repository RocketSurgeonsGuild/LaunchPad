using System.Reflection;
using Api.Functional.Keryx.Contracts;
using Api.Functional.Keryx.Server.ProtoFirst;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.HotChocolate;
namespace Api.Functional.Keryx.Server;

public static class ServerApp
{
    /// <summary>
    ///     A document the application registers itself, by a name LaunchPad would give one of its documents, listing the operations of
    ///     <paramref name="groupName" />. It is here because <c>AddOpenApi</c> is intercepted where it is called, which only the server sets up.
    /// </summary>
    public static IServiceCollection AddOwnOpenApiDocument(this IServiceCollection services, string name, string groupName) =>
        services.AddOpenApi(name, options => options.ShouldInclude = description => string.Equals(description.GroupName, groupName, StringComparison.Ordinal));

    /// <summary>
    ///     Starts the server with the generated Minimal API endpoints, the generated controllers on the same routes, or the generated gRPC service.
    ///     With <paramref name="unions" />, the Launches* hosts of the same transport answer too: their operation returns a union, and the other
    ///     servers' specs (which have no such hosts) must match this one's without them.
    ///     With <paramref name="protoFirst" />, the proto-first gRPC services (ProtoFirst/) answer instead.
    ///     With <paramref name="cacheControl" />, a middleware sends that Cache-Control on every response before the endpoint runs.
    ///     <paramref name="services" /> registers what the application would before the joints run.
    ///     With <paramref name="refusals" />, the Refusals* hosts of the same transport answer too.
    ///     With <paramref name="parameters" />, the Parameters* hosts answer too, which are HTTP only.
    /// </summary>
    public static async Task<WebApplication> StartAsync(
        bool controllers = false,
        bool grpc = false,
        bool graphql = false,
        bool versioned = false,
        bool unions = false,
        bool protoFirst = false,
        string? cacheControl = null,
        Action<IServiceCollection>? services = null,
        bool refusals = false,
        bool parameters = false
    )
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<RocketStore>();
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, ServerJsonContext.Default));
        builder.Services.AddProblemDetails();
        builder.Services.AddFixtureOpenApi();
        services?.Invoke(builder.Services);
        // The document of each audience and version, as Foundation's LaunchPadOpenApiDocumentsJoint registers them in an application.
        Rocket.Surgery.LaunchPad.Foundation.Generated.LaunchPadOpenApiDocumentsRegistration.AddLaunchPadOpenApiDocuments(builder.Services);
        builder.Services.AddKeryx();
        // What Foundation's joints would register in a Dovetail application: the validators, which the validation behavior runs before a
        // handler, and what makes the UnprocessableEntity case a request that fails them is answered with.
        Rocket.Surgery.LaunchPad.Foundation.Generated.LaunchPadValidatorsRegistration.AddLaunchPadValidators(builder.Services);
        Rocket.Surgery.LaunchPad.Foundation.Generated.LaunchPadValidationResults.AddLaunchPadValidationResults(builder.Services);
        ContractsServices.AddValidationResults(builder.Services);
        // ScheduleLaunch requires the "launch" policy.
        if (unions) builder.Services.AddAuthorization(options => options.AddPolicy("launch", policy => policy.RequireAuthenticatedUser()));
        if (controllers)
        {
            var mvc = builder.Services.AddControllers().AddApplicationPart(typeof(ServerApp).Assembly);
            // VersionedRocketsController answers only with versioning on, so the other servers' documents (no versioned hosts) match this one's.
            mvc.ConfigureApplicationPartManager(parts => parts.FeatureProviders.Add(new WithoutOptionalControllers(versioned, unions, refusals, parameters)));
        }
        if (grpc) ProtoBuf.Grpc.Server.ServicesExtensions.AddCodeFirstGrpc(builder.Services);
        if (protoFirst) builder.Services.AddGrpc();
        // HotChocolate needs a query type; the generated mutations extend the Mutation type.
        if (graphql)
        {
            var graph = builder.Services.AddGraphQLServer().AddQueryType(d => d.Name("Query").Field("ping").Resolve("pong")).AddMutationType().AddRocketsMutations();
            if (unions) graph.AddLaunchesMutations();
            if (refusals) graph.AddRefusalsMutations();
        }
        if (versioned)
        {
            var versioning = builder.Services.AddApiVersioning();
            if (controllers) versioning.AddMvc();
        }

        var app = builder.Build();
        // An application that sets Cache-Control itself, before the endpoint answers.
        if (cacheControl is { })
        {
            app.Use(
                (context, next) =>
                {
                    context.Response.Headers.CacheControl = cacheControl;
                    return next(context);
                }
            );
        }

        app.MapOpenApi();
        // With controllers, VersionedRocketsController answers the same routes instead.
        if (versioned && !controllers)
        {
            app.MapVersionedRocketsEndpoints();
            app.MapQueryVersionedRocketsEndpoints();
        }
        if (protoFirst)
        {
            app.MapProtoRocketsService();
            app.MapProtoLaunchesService();
        }
        else if (graphql)
        {
            app.MapGraphQL();
            app.MapRocketsEndpoints();
        }
        else if (grpc)
        {
            app.MapRocketsService();
            if (unions) app.MapLaunchesService();
            if (refusals) app.MapRefusalsService();
        }
        else if (controllers)
        {
            app.MapControllers();
        }
        else
        {
            app.MapRocketsEndpoints();
            if (unions) app.MapLaunchesEndpoints();
            if (refusals) app.MapRefusalsEndpoints();
            if (parameters) app.MapParametersEndpoints();
        }

        await app.StartAsync();
        return app;
    }
}

// The controllers of the optional hosts answer only when asked for, so the other servers' documents match this one's.
internal sealed class WithoutOptionalControllers(bool versioned, bool unions, bool refusals, bool parameters)
    : Microsoft.AspNetCore.Mvc.ApplicationParts.IApplicationFeatureProvider<Microsoft.AspNetCore.Mvc.Controllers.ControllerFeature>
{
    public void PopulateFeature(IEnumerable<Microsoft.AspNetCore.Mvc.ApplicationParts.ApplicationPart> parts, Microsoft.AspNetCore.Mvc.Controllers.ControllerFeature feature)
    {
        if (!versioned)
        {
            feature.Controllers.Remove(typeof(VersionedRocketsController).GetTypeInfo());
            feature.Controllers.Remove(typeof(QueryVersionedRocketsController).GetTypeInfo());
        }
        Type[] limited = [typeof(LimitedRocketsController), typeof(UnlimitedRocketsController), typeof(TokenRocketsController), typeof(AdminRocketsController)];
        foreach (var controller in limited) feature.Controllers.Remove(controller.GetTypeInfo());
        if (!unions) feature.Controllers.Remove(typeof(LaunchesController).GetTypeInfo());
        if (!refusals) feature.Controllers.Remove(typeof(RefusalsController).GetTypeInfo());
        if (!parameters) feature.Controllers.Remove(typeof(ParametersController).GetTypeInfo());
    }
}

[Operation<GetRocket.Request>]
[Operation<ListRockets.Request>]
[Operation<CreateRocket.Request>]
[Operation<EditRocket.Request>]
[Operation<DeleteRocket.Request>]
public static partial class RocketsEndpoints;

[Operation<GetRocket.Request>]
[Operation<ListRockets.Request>]
[Operation<CreateRocket.Request>]
[Operation<EditRocket.Request>]
[Operation<DeleteRocket.Request>]
public partial class RocketsController;

[Operation<GetRocket.Request>]
[Operation<ListRockets.Request>]
[Operation<CreateRocket.Request>]
[Operation<EditRocket.Request>]
[Operation<DeleteRocket.Request>]
public partial class RocketsService;

[Operation<CreateRocket.Request>]
[Operation<EditRocket.Request>]
[Operation<DeleteRocket.Request>]
public partial class RocketsMutations;

// LaunchRocket returns a union on every transport, ListLaunches a stream of unions (not on GraphQL, which has no streams).
[Operation<LaunchRocket.Request>(Route = "{id}")]
[Operation<RecoverRocket.Request>(Route = "{id}/recover")]
[Operation<ListLaunches.Request>]
[Operation<ScheduleLaunch.Request>(Route = "{id}/schedule", Policy = new[] { "launch" })]
[Operation<RenameRocket.Request>(Route = "{id}/name", Verb = "PUT")]
[Operation<PatchRocketName.Request>(Route = "{id}/name", Verb = "PATCH")]
[Operation<GetTaggedRocket.Request>(Route = "{id}/tagged")]
[Operation<FindTaggedRocket.Request>(Route = "{id}/found")]
// The countdown is public to read and private to start: the documents of those audiences describe them, and the internal one neither.
[Operation<GetCountdown.Request>(Route = "{id}/countdown", Audience = ApiAudience.Public)]
[Operation<StartCountdown.Request>(Route = "{id}/countdown", Audience = ApiAudience.Private)]
[Operation<EchoCountedTag.Request>(Route = "tags/counted", Verb = "PUT")]
[Operation<EchoStampedTag.Request>(Route = "tags/stamped", Verb = "PUT")]
[Operation<EchoKeyedTag.Request>(Route = "tags/keyed", Verb = "PUT")]
[Operation<EchoDatedTag.Request>(Route = "tags/dated", Verb = "PUT")]
[Operation<EchoRowTag.Request>(Route = "tags/row", Verb = "PUT")]
[Operation<EchoRevisionTag.Request>(Route = "tags/revision", Verb = "PUT")]
[Operation<EchoRequiredCountedTag.Request>(Route = "tags/required/counted", Verb = "DELETE")]
[Operation<EchoRequiredTextTag.Request>(Route = "tags/required/text", Verb = "DELETE")]
[Operation<EditRequiredTextTag.Request>(Route = "tags/required/edit", Verb = "PUT")]
[Operation<EchoListedCountedTags.Request>(Route = "tags/listed", Verb = "PUT")]
[Operation<EchoListedRowTags.Request>(Route = "tags/required/listed", Verb = "PUT")]
#pragma warning disable CS0618 // ScrubLaunch is deprecated, and exposed as a deprecated operation
[Operation<ScrubLaunch.Request>(Route = "{id}/scrub", Verb = "POST")]
#pragma warning restore CS0618
[Operation<PageRockets.Request>(Route = "paged", Verb = "GET")]
[Operation<NumberRockets.Request>(Route = "numbered", Verb = "GET")]
public static partial class LaunchesEndpoints;

[Operation<LaunchRocket.Request>(Route = "{id}")]
[Operation<RecoverRocket.Request>(Route = "{id}/recover")]
[Operation<ListLaunches.Request>]
[Operation<ScheduleLaunch.Request>(Route = "{id}/schedule", Policy = new[] { "launch" })]
[Operation<RenameRocket.Request>(Route = "{id}/name", Verb = "PUT")]
[Operation<PatchRocketName.Request>(Route = "{id}/name", Verb = "PATCH")]
[Operation<GetTaggedRocket.Request>(Route = "{id}/tagged")]
[Operation<FindTaggedRocket.Request>(Route = "{id}/found")]
// The countdown is public to read and private to start: the documents of those audiences describe them, and the internal one neither.
[Operation<GetCountdown.Request>(Route = "{id}/countdown", Audience = ApiAudience.Public)]
[Operation<StartCountdown.Request>(Route = "{id}/countdown", Audience = ApiAudience.Private)]
[Operation<EchoCountedTag.Request>(Route = "tags/counted", Verb = "PUT")]
[Operation<EchoStampedTag.Request>(Route = "tags/stamped", Verb = "PUT")]
[Operation<EchoKeyedTag.Request>(Route = "tags/keyed", Verb = "PUT")]
[Operation<EchoDatedTag.Request>(Route = "tags/dated", Verb = "PUT")]
[Operation<EchoRowTag.Request>(Route = "tags/row", Verb = "PUT")]
[Operation<EchoRevisionTag.Request>(Route = "tags/revision", Verb = "PUT")]
[Operation<EchoRequiredCountedTag.Request>(Route = "tags/required/counted", Verb = "DELETE")]
[Operation<EchoRequiredTextTag.Request>(Route = "tags/required/text", Verb = "DELETE")]
[Operation<EditRequiredTextTag.Request>(Route = "tags/required/edit", Verb = "PUT")]
[Operation<EchoListedCountedTags.Request>(Route = "tags/listed", Verb = "PUT")]
[Operation<EchoListedRowTags.Request>(Route = "tags/required/listed", Verb = "PUT")]
#pragma warning disable CS0618
[Operation<ScrubLaunch.Request>(Route = "{id}/scrub", Verb = "POST")]
#pragma warning restore CS0618
[Operation<PageRockets.Request>(Route = "paged", Verb = "GET")]
[Operation<NumberRockets.Request>(Route = "numbered", Verb = "GET")]
public partial class LaunchesController;

[Operation<LaunchRocket.Request>]
[Operation<RecoverRocket.Request>]
[Operation<ListLaunches.Request>]
[Operation<PageRockets.Request>]
[Operation<NumberRockets.Request>]
#pragma warning disable CS0618
[Operation<ScrubLaunch.Request>]
#pragma warning restore CS0618
public partial class LaunchesService;

// RecoverRocket has a description here and PageRockets remarks, and neither a summary: DescriptionTests reads both in the schema.
[Operation<LaunchRocket.Request>]
[Operation<RecoverRocket.Request>(Description = "Takes a landed rocket back into service.")]
[Operation<PageRockets.Request>]
[Operation<PatchRocketName.Request>(Input = typeof(PatchRocketNameInput))]
[Operation<PatchRocketStage.Request>(Input = typeof(PatchRocketStageInput))]
#pragma warning disable CS0618
[Operation<ScrubLaunch.Request>]
#pragma warning restore CS0618
public partial class LaunchesMutations;

/// <summary>What a GraphQL client patches a rocket with: a field it leaves out is left alone.</summary>
public partial record PatchRocketNameInput : IOptionalTracking<PatchRocketName.Request>
{
    public Guid Id { get; init; }
}

/// <inheritdoc cref="PatchRocketNameInput" />
public partial record PatchRocketStageInput : IOptionalTracking<PatchRocketStage.Request>
{
    public Guid Id { get; init; }
}

// Versions in the path: GetRocket is only in 2.0 (api/v2/versioned-rockets), CreateRocket in the host's 1.0 (api/v1/versioned-rockets). Their
// own names keep the main hosts' endpoint names (and so the OpenAPI operation ids) free of a host prefix. ScrubLaunch, in 1.0, is [Deprecated]
// with dates of its own.
[OperationHost(Group = "versioned-rockets", Version = "1.0")]
[Operation<GetRocket.Request>(Version = "2.0", Name = "GetVersionedRocket", Route = "{id}/rocket")]
[Operation<CreateRocket.Request>(Name = "CreateVersionedRocket", Route = "rocket")]
#pragma warning disable CS0618 // ScrubLaunch is deprecated, with dates of its own
[Operation<ScrubLaunch.Request>(Name = "ScrubVersionedLaunch", Route = "{id}/scrub", Verb = "POST")]
#pragma warning restore CS0618
public static partial class VersionedRocketsEndpoints;

// The same versions on a controller host.
[OperationHost(Group = "versioned-rockets", Version = "1.0")]
[Operation<GetRocket.Request>(Version = "2.0", Name = "GetVersionedRocket", Route = "{id}/rocket")]
[Operation<CreateRocket.Request>(Name = "CreateVersionedRocket", Route = "rocket")]
#pragma warning disable CS0618 // ScrubLaunch is deprecated, with dates of its own
[Operation<ScrubLaunch.Request>(Name = "ScrubVersionedLaunch", Route = "{id}/scrub", Verb = "POST")]
#pragma warning restore CS0618
public partial class VersionedRocketsController;

// The same versions in the api-version query string, mapped with Asp.Versioning.
[OperationHost(Group = "query-versioned-rockets", Version = "1.0", VersionInQueryString = true)]
[Operation<GetRocket.Request>(Version = "2.0", Name = "GetQueryVersionedRocket", Route = "{id}/rocket")]
[Operation<CreateRocket.Request>(Name = "CreateQueryVersionedRocket", Route = "rocket")]
#pragma warning disable CS0618 // ScrubLaunch is deprecated, with dates of its own
[Operation<ScrubLaunch.Request>(Name = "ScrubQueryVersionedLaunch", Route = "{id}/scrub", Verb = "POST")]
#pragma warning restore CS0618
public static partial class QueryVersionedRocketsEndpoints;

// The same on a controller host, mapped with Asp.Versioning.Mvc.
[OperationHost(Group = "query-versioned-rockets", Version = "1.0", VersionInQueryString = true)]
[Operation<GetRocket.Request>(Version = "2.0", Name = "GetQueryVersionedRocket", Route = "{id}/rocket")]
[Operation<CreateRocket.Request>(Name = "CreateQueryVersionedRocket", Route = "rocket")]
#pragma warning disable CS0618 // ScrubLaunch is deprecated, with dates of its own
[Operation<ScrubLaunch.Request>(Name = "ScrubQueryVersionedLaunch", Route = "{id}/scrub", Verb = "POST")]
#pragma warning restore CS0618
public partial class QueryVersionedRocketsController;

// A refused caller, answered by a case of the response and by an exception.
[Operation<AnswerRefusal.Request>(Route = "answered", Verb = "GET")]
[Operation<ThrowRefusal.Request>(Route = "thrown", Verb = "GET")]
[Operation<ThrowRefusalWithoutResponse.Request>(Route = "without-response", Verb = "DELETE")]
[Operation<StreamRefusal.Request>(Route = "streamed", Verb = "GET")]
public static partial class RefusalsEndpoints;

[Operation<AnswerRefusal.Request>(Route = "answered", Verb = "GET")]
[Operation<ThrowRefusal.Request>(Route = "thrown", Verb = "GET")]
[Operation<ThrowRefusalWithoutResponse.Request>(Route = "without-response", Verb = "DELETE")]
[Operation<StreamRefusal.Request>(Route = "streamed", Verb = "GET")]
public partial class RefusalsController;

[Operation<AnswerRefusal.Request>]
[Operation<ThrowRefusal.Request>]
[Operation<ThrowRefusalWithoutResponse.Request>]
[Operation<StreamRefusal.Request>]
public partial class RefusalsService;

[Operation<AnswerRefusal.Request>]
[Operation<ThrowRefusal.Request>]
[Operation<ThrowRefusalWithoutResponse.Request>]
public partial class RefusalsMutations;

// Members of types that can only be parsed through IParsable<T>.
[Operation<ReadRoute.Request>(Route = "route/{crewed}/{pad}/{stage}", Verb = "GET")]
[Operation<ReadRequiredQuery.Request>(Route = "required", Verb = "GET")]
[Operation<ReadOptionalQuery.Request>(Route = "optional", Verb = "GET")]
[Operation<ReadHeaders.Request>(Route = "headers", Verb = "GET")]
[Operation<ReadArrays.Request>(Route = "arrays", Verb = "GET")]
public static partial class ParametersEndpoints;

[Operation<ReadRoute.Request>(Route = "route/{crewed}/{pad}/{stage}", Verb = "GET")]
[Operation<ReadRequiredQuery.Request>(Route = "required", Verb = "GET")]
[Operation<ReadOptionalQuery.Request>(Route = "optional", Verb = "GET")]
[Operation<ReadHeaders.Request>(Route = "headers", Verb = "GET")]
[Operation<ReadArrays.Request>(Route = "arrays", Verb = "GET")]
public partial class ParametersController;
