using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

using Keryx;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Authorization.Tests;

/// <summary>What the handlers of one test's application did.</summary>
public sealed class Handled
{
    private int _count;
    public int Count => _count;
    public void Add() => Interlocked.Increment(ref _count);
}

public sealed record Launch(string Rocket);

public readonly union Result(Launch, Unauthorized, Forbidden);

/// <summary>Has everything else in the pipeline too: validation and an idempotency key.</summary>
public static partial class LaunchRocket
{
    [RequireScope("rockets:write")]
    [Validate]
    public sealed record Request([property: NotEmpty] string Rocket) : IRequest<Answer>
    {
        [IdempotencyKey]
        public string? Key { get; init; }
    }

    public readonly union Answer(Launch, Unauthorized, Forbidden, UnprocessableEntity, Conflict);

    private static Answer Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch(request.Rocket);
    }
}

/// <summary>The rule is on the class around the request, where nothing asks it.</summary>
[RequireScope("rockets:write")]
public static partial class RuleOnClass
{
    [AllowAnonymousRequest]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

[Authorize("Crew")]
public static partial class Around
{
    public static partial class ForeignOnOuterClass
    {
        [RequireSignedIn]
        public sealed record Request : IRequest<Result>;

        private static Result Handle(Request request, Handled handled)
        {
            handled.Add();
            return new Launch("Falcon");
        }
    }
}

public static partial class NeedsScope
{
    [RequireScope("rockets:write")]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

public static partial class NeedsTwoScopes
{
    [RequireScope("rockets:read", "rockets:write")]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

public static partial class NeedsAnyScope
{
    [RequireAnyScope("rockets:read", "rockets:write")]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

public static partial class NeedsSignIn
{
    [RequireSignedIn]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

public static partial class NeedsPolicy
{
    [RequirePolicy("Crew")]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

public static partial class NeedsMissingPolicy
{
    [RequirePolicy("Misspelled")]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

/// <summary>Nothing says how its response refuses.</summary>
public static partial class CannotAnswer
{
    [RequireSignedIn]
    public sealed record Request : IRequest<Launch>;

    private static Launch Handle(Request request, Handled handled)
    {
        handled.Add();
        return new("Falcon");
    }
}

/// <summary>A struct with a nullable value as its response, which a constraint would leave out.</summary>
public static partial class CountRockets
{
    [RequireSignedIn]
    public readonly record struct Request : IRequest<int?>;

    private static int? Handle(Request request, Handled handled)
    {
        handled.Add();
        return 1;
    }
}

public static partial class ScrubLaunch
{
    [RequireScope("rockets:write")]
    public sealed record Request : IRequest;

    private static void Handle(Request request, Handled handled) => handled.Add();
}

public static partial class WatchLaunches
{
    [RequireScope("rockets:read")]
    public sealed record Request : IStreamRequest<Launch>;

    private static async IAsyncEnumerable<Launch> Handle(Request request, Handled handled, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        handled.Add();
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        yield return new("Falcon");
        yield return new("Starship");
    }
}

public static partial class SaysNothing
{
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

public static partial class Open
{
    [AllowAnonymousRequest]
    public sealed record Request : IRequest<string>;

    // Whom the check handed on, for the test to compare.
    private static string Handle(Request request, Handled handled)
    {
        handled.Add();
        return Callers.HandedOn();
    }
}

public static partial class OpenWithRule
{
    [AllowAnonymousRequest]
    [RequireScope("rockets:write")]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

[AllowAnonymousRequest]
public abstract record OpenBase;

public static partial class DerivedFromOpen
{
    public sealed record Request : OpenBase, IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

[RequireScope("rockets:read")]
public abstract record GuardedBase;

[RequireScope("rockets:write")]
public abstract record GuardedMiddle : GuardedBase;

/// <summary>Three rules, two of them of its base classes.</summary>
public static partial class Stacked
{
    [RequireScope("launches:write")]
    public sealed record Request : GuardedMiddle, IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

/// <summary>Says that it is open, but its base class has a rule.</summary>
public static partial class OpenOnGuardedBase
{
    [AllowAnonymousRequest]
    public sealed record Request : GuardedBase, IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

/// <summary>The application's own way to ask for a policy.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequireTenantAdminAttribute : Attribute, IAuthorizeData
{
    public string? Policy { get; set; } = "TenantAdmin";
    public string? Roles { get; set; }
    public string? AuthenticationSchemes { get; set; }
}

/// <summary>The application's own requirement.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequireTenantAttribute : Attribute, IAuthorizationRequirementData
{
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new DenyAnonymousAuthorizationRequirement()];
}

/// <summary>The application's own way to open an endpoint.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AnyoneAttribute : Attribute, IAllowAnonymous;

public static partial class ForeignPolicy
{
    [RequireTenantAdmin]
    [RequireSignedIn]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

public static partial class ForeignRequirement
{
    [RequireTenant]
    [RequireSignedIn]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

public static partial class ForeignOpen
{
    [Anyone]
    [AllowAnonymousRequest]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

// Not inherited, by its own word.
[RequireTenantAdmin]
public abstract record ForeignBase;

public static partial class ForeignOnBase
{
    [RequireSignedIn]
    public sealed record Request : ForeignBase, IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

public static partial class MicrosoftAuthorize
{
    [Authorize]
    [RequireSignedIn]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

/// <summary>The build reports the blank scope, unless that is turned off.</summary>
public static partial class BlankScope
{
    [RequireScope("")]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch("Falcon");
    }
}

/// <summary>A received event, as far as the check can tell.</summary>
public static partial class OnPaymentSettled
{
    public sealed record Message(int Payment) : IRequest<string>, IDeliveredRequest;

    private static string Handle(Message message, Handled handled)
    {
        handled.Add();
        return Callers.HandedOn();
    }
}

/// <summary>A received event whose handler works as a service, and sends a request that needs one of its scopes and one that needs another.</summary>
public static partial class OnLaunchScrubbed
{
    [RunAsServiceIdentity("scrubber", "rockets:read")]
    public sealed record Message(bool Writes, bool InNewScope = false) : IRequest<string>, IDeliveredRequest;

    private static async ValueTask<string> Handle(Message message, ISender sender, IServiceScopeFactory scopes, CancellationToken cancellationToken)
    {
        await using var other = message.InNewScope ? scopes.CreateAsyncScope() : default(AsyncServiceScope?);
        var answer = await ( other?.ServiceProvider.GetRequiredService<ISender>() ?? sender ).Send<Result>(message.Writes ? new NeedsScope.Request() : new NeedsReading.Request(), cancellationToken);
        return $"{Callers.HandedOn()}: {answer.Value!.GetType().Name}";
    }
}

public static partial class NeedsReading
{
    [RequireScope("rockets:read")]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Launch(Callers.HandedOn());
    }
}

/// <summary>Sends an open request, in its own service scope or in one it opens, and says whom each handler was handed.</summary>
public static partial class SendsOpenRequest
{
    [RequireSignedIn]
    public sealed record Request(bool InNewScope) : IRequest<Answer>;

    public sealed record Answer(string Before, string Inner, string After);

    private static async ValueTask<Answer> Handle(Request request, ISender sender, IServiceScopeFactory scopes, CancellationToken cancellationToken)
    {
        var before = Callers.HandedOn();
        string inner;
        if (request.InNewScope)
        {
            await using var scope = scopes.CreateAsyncScope();
            inner = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Open.Request(), cancellationToken);
        }
        else
        {
            inner = await sender.Send(new Open.Request(), cancellationToken);
        }

        return new(before, inner, Callers.HandedOn());
    }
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

    private static Answer Handle(Request request, Handled handled)
    {
        handled.Add();
        return new Note(Callers.HandedOn(), Guid.NewGuid());
    }
}

/// <summary>Sends <see cref="SaveNote" /> in a service scope that belongs to somebody else, or to nobody.</summary>
public static partial class SavesNoteForAnother
{
    [RequireSignedIn]
    public sealed record Request(SaveNote.Request Note, ServiceIdentity? Identity) : IRequest<Note>;

    private static async ValueTask<Note> Handle(Request request, IServiceScopeFactory scopes, CancellationToken cancellationToken)
    {
        await using var scope = request.Identity is { } identity ? scopes.CreateAsyncScope(identity) : scopes.CreateAsyncScope();
        return (Note)( await scope.ServiceProvider.GetRequiredService<ISender>().Send(request.Note, cancellationToken) ).Value!;
    }
}

/// <summary>Sends a guarded request in a service scope it opens, which has no caller.</summary>
public static partial class SendsGuardedRequestInNewScope
{
    [RequireScope("rockets:write")]
    public sealed record Request : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, IServiceScopeFactory scopes, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(new NeedsScope.Request(), cancellationToken);
    }
}

/// <summary>Needs a user when it is made, which is before the check runs.</summary>
public sealed class CurrentUser(ScopeCaller caller)
{
    public string Name { get; } = caller.User?.Identity?.Name ?? throw new InvalidOperationException("There is no user.");
}

public static partial class NeedsUserInConstructor
{
    [RequireSignedIn]
    public sealed record Request : IRequest<Result>;

    private static Result Handle(Request request, CurrentUser user, Handled handled)
    {
        handled.Add();
        return new Launch(user.Name);
    }
}

[JsonSerializable(typeof(LaunchRocket.Request), TypeInfoPropertyName = "LaunchRocketRequest")]
[JsonSerializable(typeof(SaveNote.Request), TypeInfoPropertyName = "SaveNoteRequest")]
[JsonSerializable(typeof(Note))]
[JsonSerializable(typeof(Launch))]
[JsonSerializable(typeof(Unauthorized))]
[JsonSerializable(typeof(Forbidden))]
[JsonSerializable(typeof(UnprocessableEntity))]
[JsonSerializable(typeof(Conflict))]
public sealed partial class AuthorizationJsonContext : JsonSerializerContext;
