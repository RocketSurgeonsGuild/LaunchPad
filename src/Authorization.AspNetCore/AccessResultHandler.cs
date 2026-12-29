using System.Buffers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     Answers a call that an endpoint with the access rules of a request refuses, as the <see cref="Unauthorized" /> or
///     <see cref="Forbidden" /> case of the request's response is answered. The authentication schemes answer first.
/// </summary>
internal sealed class AccessResultHandler : IAuthorizationMiddlewareResultHandler
{
    private const string Bearer = "Bearer";

    // RFC 6749, appendix A.4: what a scope is made of, which is also what a quoted header value can hold as it is.
    private static readonly SearchValues<char> ScopeCharacters = SearchValues.Create([.. Enumerable.Range('!', '~' - '!' + 1).Select(it => (char)it).Except(['"', '\\'])]);

    private readonly AuthorizationMiddlewareResultHandler _schemes = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        await _schemes.HandleAsync(next, context, policy, authorizeResult).ConfigureAwait(false);
        if (authorizeResult.Succeeded || context.Response.HasStarted) return;
        var rules = policy.Requirements.OfType<AccessRequirement>().Select(it => it.Rules).ToList();
        if (rules.Count == 0) return;

        var response = context.Response;
        if (IsGrpc(context.Request))
        {
            // Whatever the scheme made of it, a redirect to a sign-in page too, a gRPC client understands only a status of its own.
            Challenge(response, authorizeResult, rules);
            AnswerGrpc(response, authorizeResult.Challenged);
            return;
        }

        // A scheme that redirects to a sign-in page, or wrote a page of its own, has answered.
        if (response.StatusCode is not ( StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden )) return;
        Challenge(response, authorizeResult, rules);
        if (response.ContentLength > 0 || !string.IsNullOrEmpty(response.ContentType)) return;

        var signedIn = response.StatusCode == StatusCodes.Status403Forbidden;
        var problem = new ProblemDetails { Status = response.StatusCode, Detail = Detail(signedIn) };
        problem.Extensions["case"] = Case(signedIn);
        // Each as the generated servers write the case: an action as an object, and a Minimal API through the problem details service.
        if (context.GetEndpoint()?.Metadata.GetMetadata<ActionDescriptor>() is { }
         && context.RequestServices.GetRequiredService<IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions.TryGetTypeInfo(typeof(ProblemDetails), out var json))
        {
            problem.Title = ReasonPhrases.GetReasonPhrase(response.StatusCode);
            await response.WriteAsJsonAsync(problem, json, "application/problem+json; charset=utf-8", context.RequestAborted).ConfigureAwait(false);
            return;
        }

        await TypedResults.Problem(problem).ExecuteAsync(context).ConfigureAwait(false);
    }

    // Every gRPC call is a POST. A GET that says it is one would get an answer with the status 200, which a cache may keep.
    private static bool IsGrpc(HttpRequest request) =>
        HttpMethods.IsPost(request.Method) && request.ContentType?.StartsWith("application/grpc", StringComparison.OrdinalIgnoreCase) is true;

    // The headers alone, which is how a gRPC server answers a call that failed before its first message.
    private static void AnswerGrpc(HttpResponse response, bool challenged)
    {
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "application/grpc";
        response.ContentLength = null;
        response.Headers.Remove("Location");
        // Grpc.Core.StatusCode: Unauthenticated and PermissionDenied. The texts need no escaping.
        response.Headers["grpc-status"] = challenged ? "16" : "7";
        response.Headers["grpc-message"] = Detail(!challenged);
        response.Headers["case"] = Case(!challenged);
    }

    private static string Detail(bool signedIn) => signedIn ? Refusals.NotAllowed : Refusals.NotSignedIn;

    private static string Case(bool signedIn) => signedIn ? nameof(Forbidden) : nameof(Unauthorized);

    // RFC 6750, section 3: the scopes to ask for, and that they are what is missing when they are.
    private static void Challenge(HttpResponse response, PolicyAuthorizationResult result, IReadOnlyCollection<AccessRules> rules)
    {
        var scopes = Scopes(rules);
        List<(string Name, string Value)> parameters = [];
        if (result.Forbidden)
        {
            // Another scope wouldn't help a caller who fails a policy.
            if (result.AuthorizationFailure?.FailureReasons.OfType<AccessFailureReason>().Any(it => it.Refusal.Unmet is RequireScopeAttribute or RequireAnyScopeAttribute) is not true) return;
            parameters.Add(("error", "insufficient_scope"));
        }

        if (scopes.Count > 0) parameters.Add(("scope", string.Join(' ', scopes)));

        var challenges = response.Headers.WWWAuthenticate.ToArray();
        if (challenges.Length == 0)
        {
            response.Headers.WWWAuthenticate = With(Bearer, parameters);
            return;
        }

        // The challenge of another scheme stays as it is: it knows no scopes.
        var bearer = Array.FindIndex(challenges, it => it is { } && ( it.Equals(Bearer, StringComparison.OrdinalIgnoreCase) || it.StartsWith(Bearer + ' ', StringComparison.OrdinalIgnoreCase) ));
        if (bearer < 0) return;
        challenges[bearer] = With(challenges[bearer]!, parameters);
        response.Headers.WWWAuthenticate = challenges;
    }

    private static string With(string challenge, IEnumerable<(string Name, string Value)> parameters)
    {
        foreach (var (name, value) in parameters)
        {
            if (challenge.Contains($"{name}=\"", StringComparison.OrdinalIgnoreCase)) continue;
            challenge += $"{( challenge.Contains('=', StringComparison.Ordinal) ? "," : "" )} {name}=\"{value}\"";
        }

        return challenge;
    }

    // A set of scopes that is enough: all of [RequireScope], and of [RequireAnyScope] the first, unless one of them is there already.
    private static List<string> Scopes(IReadOnlyCollection<AccessRules> rules)
    {
        var all = rules.SelectMany(it => it.Rules).ToList();
        var scopes = all.OfType<RequireScopeAttribute>().SelectMany(it => it.Scopes).Distinct(StringComparer.Ordinal).ToList();
        foreach (var any in all.OfType<RequireAnyScopeAttribute>().Where(any => !any.Scopes.Any(scopes.Contains))) scopes.Add(any.Scopes[0]);
        return scopes.TrueForAll(it => !it.AsSpan().ContainsAnyExcept(ScopeCharacters)) ? scopes : [];
    }
}
