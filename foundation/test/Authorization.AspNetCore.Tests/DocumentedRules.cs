using System.Collections.Concurrent;
using System.Security.Claims;

using Keryx;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.AspNetCore.Tests;

// The rules about data in docs/src/content/docs/guides/authorization.md, which applications copy. Change them together.

public sealed record Payload(Guid Id, string Name, string OwnerId);

public sealed class Payloads : ConcurrentDictionary<Guid, Payload>;

public static class CallerExtensions
{
    // The ID of the signed-in caller, or null where there is none.
    public static async ValueTask<string?> GetUserIdAsync(this ICallerProvider callers, CancellationToken cancellationToken) =>
        ( await callers.GetCallerAsync(cancellationToken) )?.Identity is ClaimsIdentity { IsAuthenticated: true } user
            ? ( user.FindFirst(ClaimTypes.NameIdentifier) ?? user.FindFirst("sub") )?.Value
            : null;
}

public static partial class RenamePayload
{
    [RequireScope("payloads:write")]
    public sealed record Request(Guid Id, string Name) : IRequest<Result>;

    public readonly union Result(Payload, NotFound, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, Payloads payloads, ICallerProvider callers, CancellationToken cancellationToken)
    {
        var userId = await callers.GetUserIdAsync(cancellationToken);
        // Somebody else's payload is not there: a Forbidden would say that it exists.
        return userId is not null && payloads.TryGetValue(request.Id, out var payload) && payload.OwnerId == userId
            ? payloads[request.Id] = payload with { Name = request.Name }
            : new NotFound($"Payload {request.Id} was not found");
    }
}

public static partial class ListPayloads
{
    [RequireScope("payloads:read")]
    public sealed record Request : IRequest<Result>;

    public readonly union Result(IReadOnlyList<Payload>, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, Payloads payloads, ICallerProvider callers, CancellationToken cancellationToken)
    {
        // Without a user there is no list. A filter that is left out in that case would show everything.
        return await callers.GetUserIdAsync(cancellationToken) is { } userId
            ? payloads.Values.Where(payload => payload.OwnerId == userId).OrderBy(payload => payload.Name).ToArray()
            : new Forbidden("Only a user has payloads");
    }
}
