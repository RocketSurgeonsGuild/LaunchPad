using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Keryx;
using Rocket.Surgery.LaunchPad.Api;
namespace Api.Aot.Contracts;

public sealed record RocketModel(Guid Id, string Name);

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

    private static ValueTask<Response> Handle(Request request, ConcurrentDictionary<Guid, RocketModel> store) { var id = Guid.NewGuid(); store[id] = new(id, request.Name); return new(new Response(id)); }
}

public static partial class EditRocket
{
    public sealed record Request(Guid Id, string Name) : IRequest<RocketModel>;

    private static ValueTask<RocketModel> Handle(Request request, ConcurrentDictionary<Guid, RocketModel> store) => new(store[request.Id] = new(request.Id, request.Name));
}

public static partial class DeleteRocket
{
    public sealed record Request(Guid Id) : IRequest;

    private static void Handle(Request request, ConcurrentDictionary<Guid, RocketModel> store) => store.TryRemove(request.Id, out _);
}

[JsonSerializable(typeof(RocketModel)), JsonSerializable(typeof(CreateRocket.Request), TypeInfoPropertyName = "CreateRocketRequest"), JsonSerializable(typeof(CreateRocket.Response), TypeInfoPropertyName = "CreateRocketResponse"), JsonSerializable(typeof(EditRocket.Request), TypeInfoPropertyName = "EditRocketRequest")]
[JsonSourceGenerationOptions(System.Text.Json.JsonSerializerDefaults.Web)]
// LaunchPad-style nested X.Request types share a simple name, so each needs its own TypeInfoPropertyName (otherwise SYSLIB1031 skips it).
public partial class RocketsJsonContext : JsonSerializerContext;
