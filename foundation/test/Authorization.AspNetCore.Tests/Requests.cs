using System.Runtime.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;

using Keryx;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.AspNetCore.Tests;

[DataContract]
public sealed record Launch([property: DataMember(Order = 1)] string By)
{
    // protobuf-net makes it before it reads the members.
    private Launch() : this("") { }
}

public readonly union Result(Launch, Unauthorized, Forbidden);

/// <summary>Whom the check used, and whom a service asks who asks LaunchPad for the caller.</summary>
public static class Caller
{
    public static async ValueTask<Launch> Of(ICallerProvider provider, CancellationToken cancellationToken)
    {
        var used = HandedOnCaller.Current?.Caller?.Identity?.Name ?? "nobody";
        var asked = ( await provider.GetCallerAsync(cancellationToken) )?.Identity?.Name ?? "nobody";
        return new(used == asked ? used : $"{used}, but the provider says {asked}");
    }
}

public static partial class LaunchRocket
{
    [RequireScope("rockets:write")]
    [DataContract] public sealed record Request : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

/// <summary>Any signed-in user, who is told their name.</summary>
public static partial class WhoAmI
{
    [RequireSignedIn]
    [DataContract] public sealed record Request : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

/// <summary>A policy of the application's, by its name.</summary>
public static partial class AbortLaunch
{
    [RequirePolicy("Director")]
    [RequireScope("rockets:write")]
    [DataContract] public sealed record Request : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

/// <summary>One of several scopes, beside one that is always needed.</summary>
public static partial class ReadLog
{
    [RequireAnyScope("logs:read", "logs:admin")]
    [RequireScope("rockets:read")]
    [DataContract] public sealed record Request : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

/// <summary>One of its scopes has quotes in it.</summary>
public static partial class LaunchEverything
{
    [RequireScope("rockets:write", "rockets:\"all\"")]
    [DataContract] public sealed record Request : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

/// <summary>Anyone may send it, signed in or not.</summary>
public static partial class Ping
{
    [AllowAnonymousRequest]
    [DataContract] public sealed record Request : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

public sealed record Note(string By, Guid Id);

/// <summary>Anyone may send it, and it has an idempotency key.</summary>
public static partial class SaveNote
{
    [AllowAnonymousRequest]
    public sealed record Request(string Text) : IRequest<Answer>
    {
        [IdempotencyKey]
        public string? Key { get; init; }
    }

    public readonly union Answer(Note, UnprocessableEntity, Conflict);

    private static Answer Handle(Request request) => new Note(HandedOnCaller.Current?.Caller?.Identity?.Name ?? "nobody", Guid.NewGuid());
}

/// <summary>States nothing, which nobody may send.</summary>
public static partial class SaysNothing
{
    [DataContract] public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request) => new Launch("anyone");
}

/// <summary>Sends <see cref="WhoAmI" /> from a service scope of its own, which it opens with its caller or without.</summary>
public static partial class SendsFromItsOwnScope
{
    [RequireSignedIn]
    [DataContract] public sealed record Request([property: DataMember(Order = 1)] bool WithCaller) : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, IServiceProvider services, IServiceScopeFactory scopes, CancellationToken cancellationToken)
    {
        await using var scope = request.WithCaller ? scopes.CreateAsyncScopeWithCallerOf(services) : scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(new WhoAmI.Request(), cancellationToken);
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Launch))]
[JsonSerializable(typeof(Note))]
[JsonSerializable(typeof(SaveNote.Request), TypeInfoPropertyName = "SaveNoteRequest")]
[JsonSerializable(typeof(LaunchRocket.Request), TypeInfoPropertyName = "LaunchRocketRequest")]
[JsonSerializable(typeof(Craft))]
[JsonSerializable(typeof(TaggedCraft))]
[JsonSerializable(typeof(RenameCraft.Request), TypeInfoPropertyName = "RenameCraftRequest")]
// A stream, which the OpenAPI document describes.
[JsonSerializable(typeof(IAsyncEnumerable<Craft>))]
internal sealed partial class RequestsJsonContext : JsonSerializerContext;
