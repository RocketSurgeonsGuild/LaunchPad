using System.Runtime.CompilerServices;

using Keryx;

using Microsoft.AspNetCore.Http;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Authorization.AspNetCore.Tests;

public sealed record Craft(string Name);

public sealed record TaggedCraft(string Name, [property: ETag] int Version);

public readonly union CraftResult(Craft, NotFound, UnprocessableEntity, Unauthorized, Forbidden);

public readonly union TaggedCraftResult(TaggedCraft, Unauthorized, Forbidden);

/// <summary>Has everything a server answers before the handler runs: a body, an entity tag it needs and a rule about a value.</summary>
public static partial class RenameCraft
{
    [Validate]
    [RequireScope("rockets:write")]
    public sealed record Request(int Id, [property: NotEmpty] string Name, [property: IfMatch] int Version) : IRequest<CraftResult>;

    private static CraftResult Handle(Request request) => new Craft(request.Name);
}

public static partial class GetCraft
{
    /// <summary>The name of a craft whose handler says itself who may keep the answer.</summary>
    public const string Shared = "shared";

    [RequireScope("rockets:read")]
    public sealed record Request(string Name) : IRequest<CraftResult>;

    private static CraftResult Handle(Request request, IHttpContextAccessor http)
    {
        if (request.Name == Shared) http.HttpContext!.Response.Headers.CacheControl = "public, max-age=60";
        return request.Name == "missing" ? new NotFound() : new Craft(request.Name);
    }
}

public static partial class GetTaggedCraft
{
    [RequireScope("rockets:read")]
    public sealed record Request : IRequest<TaggedCraftResult>;

    private static TaggedCraftResult Handle(Request request) => new TaggedCraft("tagged", 1);
}

public static partial class ListCrafts
{
    [RequireScope("rockets:read")]
    public sealed record Request : IStreamRequest<Craft>;

    private static async IAsyncEnumerable<Craft> Handle(Request request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        yield return new("listed");
    }
}

public static partial class GetWeather
{
    [AllowAnonymousRequest]
    public sealed record Request : IRequest<Craft>;

    private static Craft Handle(Request request) => new("sunny");
}

[OperationHost(Group = "crafts")]
[Operation<RenameCraft.Request>(Route = "{id}", Verb = "PUT")]
[Operation<GetCraft.Request>(Route = "named/{name}", Verb = "GET")]
[Operation<GetTaggedCraft.Request>(Route = "tagged", Verb = "GET")]
[Operation<ListCrafts.Request>(Route = "", Verb = "GET")]
[Operation<GetWeather.Request>(Route = "weather", Verb = "GET")]
public static partial class CraftsEndpoints;

[OperationHost(Group = "crafts-controller")]
[Operation<RenameCraft.Request>(Route = "{id}", Verb = "PUT", Name = "RenameCraftAction")]
[Operation<GetCraft.Request>(Route = "named/{name}", Verb = "GET", Name = "GetCraftAction")]
[Operation<GetTaggedCraft.Request>(Route = "tagged", Verb = "GET", Name = "GetTaggedCraftAction")]
[Operation<ListCrafts.Request>(Route = "", Verb = "GET", Name = "ListCraftsAction")]
[Operation<GetWeather.Request>(Route = "weather", Verb = "GET", Name = "GetWeatherAction")]
public partial class CraftsController;

[Operation<LaunchRocket.Request>]
[Operation<Ping.Request>]
public partial class CraftsService;
