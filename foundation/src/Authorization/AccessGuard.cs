using System.ComponentModel;
using System.Reflection;
using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Decides whether a request may run in one service scope. <see cref="AuthorizationCheck" /> can't run without it, so an application that
///     doesn't apply the package's joint can't send a request.
/// </summary>
/// <remarks>It keeps no answer: everything is asked again for each request.</remarks>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed partial class AccessGuard : IDisposable
{
    private readonly Lock _deliveries = new();
    private readonly ILogger _logger;
    private readonly IServiceProvider _services;
    private volatile bool _disposed;
    private Func<CancellationToken, ValueTask<ClaimsPrincipal?>>? _given;
    private IDeliveredRequest? _delivery;

    internal AccessGuard(IServiceProvider services, ScopeMarker scope, RootScope root, ILoggerFactory loggers)
    {
        _services = services;
        HasScope = !root.Is(scope);
        _logger = loggers.CreateLogger("Rocket.Surgery.LaunchPad.Authorization");
    }

    // A mediator that was used once goes on working after its scope is disposed, with this same object. The scope has no caller by then, and
    // nothing was delivered in it. A mediator of the application's root services belongs to no scope: whatever sends through it, such as a
    // singleton, does so for everybody.
    private bool HasScope => !_disposed && field;

    /// <summary>
    ///     How to ask for the caller this scope was given, or null when it was given none and <see cref="ICallerProvider" /> is asked.
    /// </summary>
    internal Func<CancellationToken, ValueTask<ClaimsPrincipal?>>? Given => _disposed ? null : Volatile.Read(ref _given);

    /// <summary>
    ///     Ends the caller of the scope.
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        Volatile.Write(ref _given, null);
    }

    /// <summary>
    ///     Gives the scope a caller, who is asked for again with each request and comes before <see cref="ICallerProvider" />. A scope is given
    ///     one once: nothing that runs in it can put somebody else in their place.
    /// </summary>
    /// <returns>Whether the scope had none.</returns>
    internal bool TryGive(Func<CancellationToken, ValueTask<ClaimsPrincipal?>> caller) => HasScope && Interlocked.CompareExchange(ref _given, caller, null) is null;

    /// <summary>
    ///     Decides about a request, and records a refusal.
    /// </summary>
    internal async ValueTask<AccessDecision> CheckAsync<TRequest>(TRequest request, CancellationToken cancellationToken)
    {
        // A delivery names its caller itself, so that is first.
        var refusal = request is IDeliveredRequest delivered ? Delivered(delivered) : null;
        var caller = await AskAsync(cancellationToken).ConfigureAwait(false);
        if (request is not IDeliveredRequest) refusal = await EvaluateAsync(AccessRules.Of<TRequest>(), caller).ConfigureAwait(false);
        if (refusal is null) return new(AccessAnswer.Allowed, caller);

        Record(typeof(TRequest), refusal, caller);
        return new(refusal.Answer, caller);
    }

    /// <summary>
    ///     Decides whether a caller may use an endpoint that has the rules of a request, and records a refusal. The transport signed the caller in,
    ///     and the request isn't there yet.
    /// </summary>
    /// <returns>Null when the caller may use it.</returns>
    internal async ValueTask<AccessRefusal?> CheckEndpointAsync(Type request, AccessRules rules, ClaimsPrincipal caller)
    {
        var refusal = await EvaluateAsync(rules, caller).ConfigureAwait(false);
        if (refusal is { }) Record(request, refusal, caller);
        return refusal;
    }

    /// <summary>
    ///     Asks the rules of a request for a caller.
    /// </summary>
    /// <returns>Null when the caller may send it.</returns>
    internal async ValueTask<AccessRefusal?> EvaluateAsync(AccessRules rules, ClaimsPrincipal? caller)
    {
        if (rules.Foreign is { } foreign)
        {
            return new(
                AccessAnswer.Forbidden,
                "foreign_attribute",
                foreign,
                $"{foreign} is an authorization attribute that no access rule of LaunchPad reads. Put what it asks for in a policy and name it with [RequirePolicy]."
            );
        }

        if (rules.Misplaced is { } misplaced)
        {
            return new(
                AccessAnswer.Forbidden,
                "misplaced_rule",
                misplaced,
                $"{misplaced} is on a class around the request, where nothing asks it. Put the access rule on the request."
            );
        }

        if (rules.Rules.Count == 0)
        {
            return rules.IsOpen
                ? null
                : new(AccessAnswer.Forbidden, "no_rule", AccessRefusal.NoRule, "The request states no access rule. Add one, or [AllowAnonymousRequest] if anyone may send it.");
        }

        if (caller is null || !CallerClaims.IsSignedIn(caller)) return new(AccessAnswer.NotSignedIn, "not_signed_in", rules.Rules[0].ToString());

        // All of them first, so that a mistake in the application is logged whoever the caller is.
        var requirements = new List<(AccessRuleAttribute Rule, IReadOnlyList<IAuthorizationRequirement> Requirements)>(rules.Rules.Count);
        foreach (var rule in rules.Rules)
        {
            var (required, mistake) = await RequirementsAsync(rule).ConfigureAwait(false);
            if (mistake is { }) return mistake;
            requirements.Add((rule, required));
        }

        // Asked for here and not injected: the application's handlers may need services that nobody but a signed-in caller can have.
        var authorization = _services.GetRequiredService<IAuthorizationService>();
        foreach (var (rule, required) in requirements)
        {
            var result = await authorization.AuthorizeAsync(caller, null, required).ConfigureAwait(false);
            if (!result.Succeeded) return new(AccessAnswer.Forbidden, "rule_not_met", rule.ToString()) { Unmet = rule };
        }

        return null;
    }

    /// <summary>
    ///     Asks who the caller of the scope is now: a signed-in user, or null.
    /// </summary>
    internal async ValueTask<ClaimsPrincipal?> CallerAsync(CancellationToken cancellationToken) =>
        await AskAsync(cancellationToken).ConfigureAwait(false) is { } caller && CallerClaims.IsSignedIn(caller) ? caller : null;

    /// <summary>
    ///     Asks who the caller of the scope is now, and tells nobody from somebody who isn't known: a signed-in user, a principal without an
    ///     authenticated identity where nobody is signed in, or null where nothing says who it is.
    /// </summary>
    internal async ValueTask<ClaimsPrincipal?> AskAsync(CancellationToken cancellationToken)
    {
        if (!HasScope) return null;
        ClaimsPrincipal? caller;
        if (Given is { } given) caller = await given(cancellationToken).ConfigureAwait(false);
        else if (HasScope && _services.GetService<ICallerProvider>() is { } provider) caller = await provider.GetCallerAsync(cancellationToken).ConfigureAwait(false);
        else return null;
        // The scope may have ended meanwhile.
        return HasScope ? caller : null;
    }

    // Whether the request was delivered in this scope, which then gets the service identity the request names, or nobody: a delivery has no user,
    // whatever ICallerProvider says, and that is known, so what its handler sends can have an idempotency key.
    private AccessRefusal? Delivered(IDeliveredRequest request)
    {
        if (!HasScope || !ReferenceEquals(_services.GetService<IDeliveries>()?.Delivered, request))
        {
            return new(
                AccessAnswer.Forbidden,
                "not_delivered",
                AccessRefusal.NoRule,
                "Only LaunchPad delivers this request, and it didn't deliver this one in this service scope. Something else sent it, or the package that delivers it isn't registered."
            );
        }

        var identity = request.GetType().GetCustomAttribute<RunAsServiceIdentityAttribute>(false)?.Identity;
        lock (_deliveries)
        {
            // It may be sent again in its scope, also at the same time.
            if (ReferenceEquals(_delivery, request)) return null;
            if (TryGive(identity is { } service ? _ => new(new ServicePrincipal(service)) : static _ => new(new ClaimsPrincipal(new ClaimsIdentity()))))
            {
                _delivery = request;
                return null;
            }

            return new(
                AccessAnswer.Forbidden,
                "caller_already_given",
                AccessRefusal.NoRule,
                "The service scope of the delivery has a caller already, so its handler can't run as the service identity the request names, or as nobody. Deliver each event in a new scope."
            );
        }
    }

    private async ValueTask<(IReadOnlyList<IAuthorizationRequirement> Requirements, AccessRefusal? Mistake)> RequirementsAsync(AccessRuleAttribute rule)
    {
        var requirements = new List<IAuthorizationRequirement>();
        if (rule is IAuthorizationRequirementData data) requirements.AddRange(data.GetRequirements());
        if (rule is IAuthorizeData { Policy: { } name })
        {
            var policy = await _services.GetRequiredService<IAuthorizationPolicyProvider>().GetPolicyAsync(name).ConfigureAwait(false);
            if (policy is null) return Mistake("policy_not_found", $"There is no policy \"{name}\". Add it with AddAuthorizationCore() or AddAuthorization().");
            if (policy.AuthenticationSchemes.Count > 0)
            {
                return Mistake("policy_with_schemes", $"The policy \"{name}\" names authentication schemes, and the mediator can't sign anyone in. Such a policy belongs on the operation.");
            }

            requirements.AddRange(policy.Requirements);
        }

        // A rule that asks for nothing would let everybody in, if somebody else's authorization service said so.
        return requirements.Count > 0 ? (requirements, null) : Mistake("no_requirement", "The rule has no requirement, so nothing says who meets it.");

        (IReadOnlyList<IAuthorizationRequirement>, AccessRefusal?) Mistake(string reason, string mistake) =>
            ([], new(AccessAnswer.Forbidden, reason, rule.ToString(), mistake));
    }

    private void Record(Type type, AccessRefusal refusal, ClaimsPrincipal? caller)
    {
        var request = type.FullName ?? type.Name;
        if (refusal.Mistake is { } mistake)
        {
            LogMistake(_logger, request, CallerClaims.Id(caller), refusal.Rule, refusal.Reason, mistake);
        }
        else
        {
            LogRefusal(_logger, request, CallerClaims.Id(caller), refusal.Rule, refusal.Reason);
        }

        AuthorizationInstrumentation.RecordRefusal(request, refusal.Rule, refusal.Reason);
    }

    [LoggerMessage(1, LogLevel.Information, "Refused {Request} from {Caller} because of {Rule}: {Reason}", EventName = "RequestRefused")]
    private static partial void LogRefusal(ILogger logger, string request, string caller, string rule, string reason);

    [LoggerMessage(2, LogLevel.Error, "Refused {Request} from {Caller} because of {Rule}: {Reason}. {Mistake}", EventName = "RequestRefusedByMistake")]
    private static partial void LogMistake(ILogger logger, string request, string caller, string rule, string reason, string mistake);
}

/// <summary>
///     Stands for one service scope.
/// </summary>
internal sealed class ScopeMarker;

/// <summary>
///     Knows the application's root services, which a singleton gets. It compares what they hold and not the providers: a container of the
///     application's own, such as Autofac, makes more than one provider for the same scope.
/// </summary>
internal sealed class RootScope(IServiceProvider root)
{
    private readonly Lazy<ScopeMarker?> _marker = new(
        () =>
        {
            try
            {
                return root.GetService<ScopeMarker>();
            }
            catch (InvalidOperationException)
            {
                // Service scopes are validated, so the root services can't have a marker, nor a guard.
                return null;
            }
        }
    );

    public bool Is(ScopeMarker scope) => ReferenceEquals(_marker.Value, scope);
}
