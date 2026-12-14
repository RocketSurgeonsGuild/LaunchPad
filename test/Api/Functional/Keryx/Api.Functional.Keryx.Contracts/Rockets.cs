using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using Keryx;
using Rocket.Surgery.LaunchPad.Api;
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
    public ScheduleLaunchResult(Rocket.Surgery.LaunchPad.Foundation.UnprocessableEntity value) => Value = value;
    public object? Value { get; }

    public static implicit operator ScheduleLaunchResult(RocketModel value) => new(value);
    public static implicit operator ScheduleLaunchResult(RocketNotFound value) => new(value);
    public static implicit operator ScheduleLaunchResult(Rocket.Surgery.LaunchPad.Foundation.UnprocessableEntity value) => new(value);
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
