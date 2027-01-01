using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Keryx;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;
namespace Api.Aot.Contracts;

public sealed record RocketModel(Guid Id, string Name);

[Event(Name = "rocket.added")]
public sealed partial record RocketAdded(Guid Id, string Name);

// Published and listed as the union, and written as its case.
[Event]
#pragma warning disable SYSLIB1227 // Its cases can't be told apart when they are read, and an event is only written.
public readonly partial union RocketFate(RocketRetired, RocketLost);
#pragma warning restore SYSLIB1227

public sealed record RocketRetired(Guid Id);

public sealed record RocketLost(string LastContact);

// Types inside an event, which the AsyncAPI documents name: a union, an object and an enum.
[Event]
public sealed partial record RocketReviewed(
    RocketFate Fate,
    RocketFate? Before,
    IReadOnlyList<RocketFate> Others,
    [property: System.ComponentModel.Description("Who signs it off.")] Reviewer By,
    IReadOnlyList<Reviewer> With
);

public sealed record Reviewer(string Name, ReviewerRole Role);

public enum ReviewerRole { Engineer, Pilot }

// Keryx handles a request in the assembly that declares it, so each handler is beside its request.
public static partial class GetRocket
{
    public sealed record Request(Guid Id) : IRequest<RocketModel?>;

    private static ValueTask<RocketModel?> Handle(Request request, ConcurrentDictionary<Guid, RocketModel> store) => new(store.TryGetValue(request.Id, out var r) ? r : null);
}

public static partial class ListRockets
{
    public sealed record Request(string? Name) : IStreamRequest<RocketModel>;

    private static async IAsyncEnumerable<RocketModel> Handle(Request request, ConcurrentDictionary<Guid, RocketModel> store, [EnumeratorCancellation] CancellationToken ct)
    {
        foreach (var r in store.Values.Where(r => request.Name is null || r.Name == request.Name)) { await Task.Yield(); yield return r; }
    }
}

public static partial class CreateRocket
{
    public sealed record Request(string Name) : IRequest<Response>;
    [Creates(typeof(GetRocket.Request))] public sealed record Response(Guid Id);

    private static async ValueTask<Response> Handle(Request request, ConcurrentDictionary<Guid, RocketModel> store, IEventPublisher events, IEventPusher clients, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        store[id] = new(id, request.Name);
        // To the topic, and to the clients that are connected.
        var added = new RocketAdded(id, request.Name);
        await events.PublishAsync(added, cancellationToken: ct);
        await clients.PushAsync(added, ct);
        return new(id);
    }
}

public static partial class EditRocket
{
    public sealed record Request(Guid Id, string Name) : IRequest<RocketModel>;

    private static ValueTask<RocketModel> Handle(Request request, ConcurrentDictionary<Guid, RocketModel> store) => new(store[request.Id] = new(request.Id, request.Name));
}

public static partial class DeleteRocket
{
    public sealed record Request(Guid Id) : IRequest;

    private static async ValueTask Handle(Request request, ConcurrentDictionary<Guid, RocketModel> store, IEventPusher clients, CancellationToken ct)
    {
        if (store.TryRemove(request.Id, out _)) await clients.PushAsync<RocketFate>(new RocketRetired(request.Id), ct);
    }
}

[JsonSerializable(typeof(RocketModel)), JsonSerializable(typeof(CreateRocket.Request), TypeInfoPropertyName = "CreateRocketRequest"), JsonSerializable(typeof(CreateRocket.Response), TypeInfoPropertyName = "CreateRocketResponse"), JsonSerializable(typeof(EditRocket.Request), TypeInfoPropertyName = "EditRocketRequest")]
[JsonSerializable(typeof(RocketAdded)), JsonSerializable(typeof(RocketFate)), JsonSerializable(typeof(RocketReviewed))]
[JsonSourceGenerationOptions(System.Text.Json.JsonSerializerDefaults.Web)]
// LaunchPad-style nested X.Request types share a simple name, so each needs its own TypeInfoPropertyName (otherwise SYSLIB1031 skips it).
public partial class RocketsJsonContext : JsonSerializerContext;
