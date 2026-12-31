using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using Keryx;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
using Rules = Rocket.Surgery.LaunchPad.Validation.Rules;
namespace Api.Functional.Keryx.Contracts;

// The requests are structs. System.Text.Json builds a struct through its parameterless constructor, so the OpenAPI document doesn't mark a
// positional member required the way it does a record class's; [Required] does.
// Keryx handles a request in the assembly that declares it, so each handler is nested beside its request.

[DataContract] public sealed record RocketModel([property: DataMember(Order = 1)] Guid Id, [property: DataMember(Order = 2)] string Name);

public static partial class GetRocket
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] Guid Id) : IRequest<RocketModel?>;

    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask<RocketModel?> Handle(Request request, CancellationToken cancellationToken) =>
            new(store.Find(request.Id) is { } name ? new RocketModel(request.Id, name) : null);
    }
}

public static partial class ListRockets
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] string? Name) : IStreamRequest<RocketModel>;

    public sealed partial class Handler(RocketStore store)
    {
        private async IAsyncEnumerable<RocketModel> Handle(Request request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (var (id, name) in store.All(request.Name)) { await Task.Yield(); yield return new(id, name); }
        }
    }
}

public static partial class CreateRocket
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1), Required] string Name) : IRequest<Response>;
    [Creates(typeof(GetRocket.Request))][DataContract] public sealed record Response([property: DataMember(Order = 1)] Guid Id);

    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask<Response> Handle(Request request, CancellationToken cancellationToken) => new(new Response(store.Add(request.Name)));
    }
}

public static partial class EditRocket
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1), Required] Guid Id, [property: DataMember(Order = 2), Required] string Name) : IRequest<RocketModel>;

    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask<RocketModel> Handle(Request request, CancellationToken cancellationToken)
        {
            store.Set(request.Id, request.Name);
            return new(new RocketModel(request.Id, request.Name));
        }
    }
}

public static partial class DeleteRocket
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] Guid Id) : IRequest;

    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask Handle(Request request, CancellationToken cancellationToken)
        {
            store.Remove(request.Id);
            return default;
        }
    }
}

// A union response (C# 15's lowering of `union LaunchRocketResult(RocketModel, RocketNotFound, NotReady)`), served only by the Launches* hosts:
// the value case answers 200, RocketNotFound 404 from its name, NotReady 422 from [ApiError].
/// <summary>No rocket has the id.</summary>
/// <param name="Id">The id that wasn't found.</param>
[DataContract] public sealed record RocketNotFound([property: DataMember(Order = 1)] Guid Id);

/// <summary>The rocket can't launch yet.</summary>
/// <param name="Reason">Why it can't.</param>
[ApiError(422, GrpcStatus = 9, GraphQLCode = "UNPROCESSABLE")]
[DataContract] public sealed record NotReady([property: DataMember(Order = 1)] string Reason);

[System.Runtime.CompilerServices.Union]
public readonly struct LaunchRocketResult : System.Runtime.CompilerServices.IUnion
{
    public LaunchRocketResult(RocketModel value) => Value = value;
    public LaunchRocketResult(RocketNotFound value) => Value = value;
    public LaunchRocketResult(NotReady value) => Value = value;
    public object? Value { get; }

    public static implicit operator LaunchRocketResult(RocketModel value) => new(value);
    public static implicit operator LaunchRocketResult(RocketNotFound value) => new(value);
    public static implicit operator LaunchRocketResult(NotReady value) => new(value);
}

public static partial class LaunchRocket
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] Guid Id) : IRequest<LaunchRocketResult>;

    public sealed partial class Handler(RocketStore store)
    {
        // An unknown rocket isn't found, a rocket named "Grounded" isn't ready, any other one launches.
        private ValueTask<LaunchRocketResult> Handle(Request request, CancellationToken cancellationToken) =>
            new(
                store.Find(request.Id) switch
                {
                    null => new RocketNotFound(request.Id),
                    "Grounded" => new NotReady("grounded"),
                    var name => new RocketModel(request.Id, name),
                }
            );
    }
}

// Optimistic concurrency, served only by the Launches* Minimal API and controller hosts: the response's [ETag] member is its ETag header, the
// request's [IfMatch] member has every tag of If-Match, and a request none of whose tags is current answers 412 from the case's name.
[DataContract]
public sealed record TaggedRocket(
    [property: DataMember(Order = 1)] Guid Id,
    [property: DataMember(Order = 2)] string Name,
    [property: DataMember(Order = 3), ETag] string Version
);

/// <summary>The rocket changed since the caller read it.</summary>
[DataContract] public sealed record RocketPreconditionFailed;

[System.Runtime.CompilerServices.Union]
public readonly struct RenameRocketResult : System.Runtime.CompilerServices.IUnion
{
    public RenameRocketResult(TaggedRocket value) => Value = value;
    public RenameRocketResult(RocketNotFound value) => Value = value;
    public RenameRocketResult(RocketPreconditionFailed value) => Value = value;
    public object? Value { get; }
}

public static partial class RenameRocket
{
    [DataContract]
    public readonly record struct Request(
        [property: DataMember(Order = 1)] Guid Id,
        [property: DataMember(Order = 2), Required] string Name,
        [property: DataMember(Order = 3), IfMatch] IReadOnlyList<string>? IfMatch
    ) : IRequest<RenameRocketResult>;

    public sealed partial class Handler(RocketStore store)
    {
        // The entity tag of a rocket is its name, which the caller treats as opaque. A request without one renames whatever is there.
        private ValueTask<RenameRocketResult> Handle(Request request, CancellationToken cancellationToken)
        {
            if (store.Find(request.Id) is not { } current) return new(new RenameRocketResult(new RocketNotFound(request.Id)));
            if (request.IfMatch is { } tags && !tags.ContainsEntityTag(current)) return new(new RenameRocketResult(new RocketPreconditionFailed()));
            store.Set(request.Id, request.Name);
            return new(new RenameRocketResult(new TaggedRocket(request.Id, request.Name, request.Name)));
        }
    }
}

// Conditional GET: the response's [ETag] member answers 304 for a matching If-None-Match, after the handler ran. GetTaggedRocket answers a
// union, FindTaggedRocket a nullable response, so both of a controller's ways to answer are covered.
[System.Runtime.CompilerServices.Union]
public readonly struct GetTaggedRocketResult : System.Runtime.CompilerServices.IUnion
{
    public GetTaggedRocketResult(TaggedRocket value) => Value = value;
    public GetTaggedRocketResult(RocketNotFound value) => Value = value;
    public object? Value { get; }
}

public static partial class GetTaggedRocket
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] Guid Id) : IRequest<GetTaggedRocketResult>;

    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask<GetTaggedRocketResult> Handle(Request request, CancellationToken cancellationToken) =>
            new(
                store.Find(request.Id) is { } name
                    ? new GetTaggedRocketResult(new TaggedRocket(request.Id, name, name))
                    : new GetTaggedRocketResult(new RocketNotFound(request.Id))
            );
    }
}

public static partial class FindTaggedRocket
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] Guid Id) : IRequest<TaggedRocket?>;

    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask<TaggedRocket?> Handle(Request request, CancellationToken cancellationToken) =>
            new(store.Find(request.Id) is { } name ? new TaggedRocket(request.Id, name, name) : null);
    }
}

// RenameRocket as a patch: the generated HandlePatch applies the name to the request GetRequest loads and copies the patch's [IfMatch] member
// over that request's, so RenameRocket's handler checks the entity tag for PATCH too.
public static partial class PatchRocketName
{
    [DataContract]
    public readonly partial record struct Request(
        [property: DataMember(Order = 1)] Guid Id
    ) : IRequest<RenameRocketResult>, IPropertyTracking<RenameRocket.Request>
    {
        [DataMember(Order = 3), IfMatch] public IReadOnlyList<string>? IfMatch { get; init; }
    }

    public sealed partial class Handler(RocketStore store, ISender sender)
    {
        private ValueTask<RenameRocketResult> Handle(Request request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);

        // The current entity tag is loaded too, so a patch without If-Match proves the copy replaces it with null.
        private partial ValueTask<RenameRocket.Request> GetRequest(Request request, CancellationToken cancellationToken) =>
            new(new RenameRocket.Request(request.Id, store.Find(request.Id) ?? "", store.Find(request.Id) is { } current ? [current] : null));
    }
}

/// <summary>What this library's joints would register in a Dovetail application, for a server that applies none.</summary>
public static class ContractsServices
{
    /// <summary>Adds what makes the UnprocessableEntity case that a request with broken rules is answered with.</summary>
    /// <param name="services">The services.</param>
    public static void AddValidationResults(Microsoft.Extensions.DependencyInjection.IServiceCollection services) =>
        Rocket.Surgery.LaunchPad.Foundation.Generated.LaunchPadValidationResults.AddLaunchPadValidationResults(services);
}

// What a patch does to each kind of member, served only by the GraphQL mutations: an enum, and a text that must not be empty. Nothing is stored:
// every rocket is a Falcon in its first stage.
public enum RocketStage { First, Second }

[DataContract] public sealed record StagedRocket([property: DataMember(Order = 1)] string Name, [property: DataMember(Order = 2)] RocketStage Stage);

[System.Runtime.CompilerServices.Union]
public readonly struct StageRocketResult : System.Runtime.CompilerServices.IUnion
{
    public StageRocketResult(StagedRocket value) => Value = value;
    public StageRocketResult(UnprocessableEntity value) => Value = value;
    public object? Value { get; }
}

public static partial class StageRocket
{
    [DataContract, Rules.Validate]
    public readonly record struct Request(
        [property: DataMember(Order = 1)] Guid Id,
        [property: DataMember(Order = 2), Rules.NotEmpty] string Name,
        [property: DataMember(Order = 3)] RocketStage Stage
    ) : IRequest<StageRocketResult>;

    public sealed partial class Handler
    {
        private ValueTask<StageRocketResult> Handle(Request request, CancellationToken cancellationToken) => new(new StageRocketResult(new StagedRocket(request.Name, request.Stage)));
    }
}

public static partial class PatchRocketStage
{
    [DataContract]
    public readonly partial record struct Request([property: DataMember(Order = 1)] Guid Id) : IRequest<StageRocketResult>, IPropertyTracking<StageRocket.Request>;

    public sealed partial class Handler(ISender sender)
    {
        private ValueTask<StageRocketResult> Handle(Request request, CancellationToken cancellationToken) => HandlePatch(request, cancellationToken);

        private partial ValueTask<StageRocket.Request> GetRequest(Request request, CancellationToken cancellationToken) => new(new StageRocket.Request(request.Id, "Falcon", RocketStage.First));
    }
}

// Work accepted and finished later, served only by the Launches* Minimal API and controller hosts: StartCountdown answers 202 with a Location
// for GetCountdown's operation, and its [RetryAfter] member is sent as Retry-After. The countdown is done as soon as it starts.
[DataContract] public sealed record Countdown([property: DataMember(Order = 1)] Guid Id, [property: DataMember(Order = 2)] bool Done);

public static partial class GetCountdown
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] Guid Id) : IRequest<Countdown>;

    public sealed partial class Handler
    {
        private ValueTask<Countdown> Handle(Request request, CancellationToken cancellationToken) => new(new Countdown(request.Id, true));
    }
}

public static partial class StartCountdown
{
    /// <summary>
    /// Starts the countdown of a rocket.
    /// </summary>
    /// <param name="Id">The id of the countdown.</param>
    /// <param name="Seconds">How long the caller waits before it asks how the countdown is going; none when it is null.</param>
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] Guid Id, [property: DataMember(Order = 2)] double? Seconds) : IRequest<Response>;

    [Starts<GetCountdown.Request>]
    [DataContract]
    public sealed record Response([property: DataMember(Order = 1)] Guid Id, [property: DataMember(Order = 2), RetryAfter] TimeSpan? RetryAfter);

    public sealed partial class Handler
    {
        private ValueTask<Response> Handle(Request request, CancellationToken cancellationToken) =>
            new(new Response(request.Id, request.Seconds is { } seconds ? TimeSpan.FromSeconds(seconds) : null));
    }
}

// A stream of unions: launches every rocket in order, and ends with NotReady at the first grounded one.
public static partial class ListLaunches
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] string? Name) : IStreamRequest<LaunchRocketResult>;

    public sealed partial class Handler(RocketStore store)
    {
        private async IAsyncEnumerable<LaunchRocketResult> Handle(Request request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            // By name, so the tests know the order: "Falcon" streams before "Grounded" ends the stream.
            foreach (var (id, name) in store.All(request.Name).OrderBy(r => r.Name, StringComparer.Ordinal))
            {
                await Task.Yield();
                yield return name == "Grounded" ? new NotReady("grounded") : new RocketModel(id, name);
            }
        }
    }
}

// Schedules a launch: served only by the Launches* Minimal API and controller hosts, with a policy, so their OpenAPI document shows the
// validation rules of its body (read by the generators at compile time) and the 401 and 403 it can answer. The request says [Validate], so
// LaunchPad's validation checks it before the handler, and answers one that fails with the UnprocessableEntity case of its response.
[System.Runtime.CompilerServices.Union]
public readonly struct ScheduleLaunchResult : System.Runtime.CompilerServices.IUnion
{
    public ScheduleLaunchResult(RocketModel value) => Value = value;
    public ScheduleLaunchResult(RocketNotFound value) => Value = value;
    public ScheduleLaunchResult(UnprocessableEntity value) => Value = value;
    public object? Value { get; }

    public static implicit operator ScheduleLaunchResult(RocketModel value) => new(value);
    public static implicit operator ScheduleLaunchResult(RocketNotFound value) => new(value);
    public static implicit operator ScheduleLaunchResult(UnprocessableEntity value) => new(value);
}

public static partial class ScheduleLaunch
{
    /// <summary>Books a launch window for a rocket.</summary>
    /// <param name="Id">The rocket.</param>
    /// <param name="Window">The launch window's name.</param>
    /// <param name="Crew">How many crew fly.</param>
    /// <param name="Contact">Who to tell about changes.</param>
    [DataContract]
    [Rules.Validate]
    public readonly record struct Request(
        [property: DataMember(Order = 1)] Guid Id,
        [property: DataMember(Order = 2), Rules.NotEmpty, Rules.MaxLength(40), Rules.Matches("^[A-Za-z ]+$")] string Window,
        [property: DataMember(Order = 3), Rules.InclusiveBetween(1, 10)] int Crew,
        [property: DataMember(Order = 4), Rules.EmailAddress] string? Contact
    ) : IRequest<ScheduleLaunchResult>;

    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask<ScheduleLaunchResult> Handle(Request request, CancellationToken cancellationToken) =>
            new(store.Find(request.Id) is { } name ? new RocketModel(request.Id, name) : new RocketNotFound(request.Id));
    }
}

// A deprecated operation, served only by the Launches* hosts: [Obsolete] on the request deprecates it in the OpenAPI document, the GraphQL
// schema and the .proto, with the message as the reason.
public static partial class ScrubLaunch
{
    // Its own dates, which the HTTP servers send in place of the policies of its version.
    [Obsolete("Use LaunchRocket instead.")]
    [Deprecated("2026-01-01", Sunset = "2027-01-01", Link = "https://example.com/launches/scrub")]
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] Guid Id) : IRequest<LaunchRocketResult>;

#pragma warning disable CS0618 // the handler of a deprecated request names it
    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask<LaunchRocketResult> Handle(Request request, CancellationToken cancellationToken) =>
            new(store.Find(request.Id) is { } name ? new RocketModel(request.Id, name) : new RocketNotFound(request.Id));
    }
#pragma warning restore CS0618
}

// An error case whose [ApiError] names only an HTTP status, served only by the Launches* hosts: gRPC's status and GraphQL's code follow from it.
/// <summary>The rocket was scrapped and won't be back.</summary>
/// <param name="Id">The id of the rocket.</param>
[ApiError(410)]
[DataContract] public sealed record Scrapped([property: DataMember(Order = 1)] Guid Id);

public readonly union RecoverRocketResult(RocketModel, Scrapped);

public static partial class RecoverRocket
{
    [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] Guid Id) : IRequest<RecoverRocketResult>;

    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask<RecoverRocketResult> Handle(Request request, CancellationToken cancellationToken) =>
            new(store.Find(request.Id) is { } name ? new RocketModel(request.Id, name) : new Scrapped(request.Id));
    }
}

// Paged lists, served only by the Launches* hosts: PageRockets reads the rockets whose name starts with a prefix by cursor, NumberRockets by
// page number, both in name order. The HTTP servers send the Link header of each page. GraphQL serves PageRockets as a mutation, since the
// generators write no queries.
public static partial class PageRockets
{
#pragma warning disable RCS1138 // No summary, on purpose: the GraphQL field is described by the remarks alone (DescriptionTests).
    /// <summary>
    /// 
    /// </summary>
    /// <remarks>Reads a page of the rockets whose name starts with the prefix.</remarks>
#pragma warning restore RCS1138
    [ApiOperation(GraphQLOperation = GraphQLOperation.Mutation)]
    [DataContract]
    public readonly record struct Request(
        [property: DataMember(Order = 1)] string? Prefix,
        [property: DataMember(Order = 2)] string? After,
        [property: DataMember(Order = 3)] int? Limit
    ) : IRequest<CursorPage<RocketModel>>, ICursorPageRequest;

    public sealed partial class Handler(RocketStore store)
    {
        // The cursor is the position of the page's first rocket.
        private ValueTask<CursorPage<RocketModel>> Handle(Request request, CancellationToken cancellationToken)
        {
            var rockets = Paging.Rockets(store, request.Prefix);
            var start = int.TryParse(request.After, System.Globalization.CultureInfo.InvariantCulture, out var after) ? after : 0;
            var limit = request.Limit ?? 2;
            var items = rockets.Skip(start).Take(limit).ToArray();
            var next = start + limit < rockets.Length ? ( start + limit ).ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
            return new(new CursorPage<RocketModel>(items, next));
        }
    }
}

public static partial class NumberRockets
{
    [DataContract]
    public readonly record struct Request(
        [property: DataMember(Order = 1)] string? Prefix,
        [property: DataMember(Order = 2)] int? Page,
        [property: DataMember(Order = 3)] int? PageSize
    ) : IRequest<OffsetPage<RocketModel>>, IOffsetPageRequest;

    public sealed partial class Handler(RocketStore store)
    {
        private ValueTask<OffsetPage<RocketModel>> Handle(Request request, CancellationToken cancellationToken)
        {
            var rockets = Paging.Rockets(store, request.Prefix);
            var page = request.Page ?? 1;
            var size = request.PageSize ?? 2;
            var items = rockets.Skip(( page - 1 ) * size).Take(size).ToArray();
            return new(new OffsetPage<RocketModel>(items, page, size, rockets.Length));
        }
    }
}

internal static class Paging
{
    public static RocketModel[] Rockets(RocketStore store, string? prefix) =>
        [.. store.All(null).Where(r => prefix is null || r.Name.StartsWith(prefix, StringComparison.Ordinal)).OrderBy(r => r.Name, StringComparer.Ordinal).Select(r => new RocketModel(r.Id, r.Name))];
}
