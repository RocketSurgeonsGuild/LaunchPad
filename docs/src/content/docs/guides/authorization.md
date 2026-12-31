---
title: Decide who may do what
description: Give every request an access rule, sign users in, name the services that work in the background, and cover what the rules can't see, such as who owns a rocket.
---

This guide takes an application from no rules at all to one where every request says who may send it. It then covers what LaunchPad leaves to you.
[Authorization](../../concepts/authorization/) describes every rule, transport and answer; this page is the way through.

The [samples](#see-it-run) sign in and name their services as described here, and
[a test](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/foundation/test/Authorization.AspNetCore.Tests/DocumentedRules.cs) runs the code of
[the rules about data](#rules-about-the-data).

## Give each request a rule

Reference the package in the library that declares the requests, and in each application:

```xml
<PackageReference Include="Rocket.Surgery.LaunchPad.Authorization" Version="1.0.0" />
```

Every request without a rule is now a build error. Name your scopes once, and put one on each request:

```csharp title="Scopes.cs"
public static class Scopes
{
    public const string ReadRockets = "rockets:read";
    public const string WriteRockets = "rockets:write";
}
```

```csharp title="GetRocket.cs"
public static partial class GetRocket
{
    [RequireScope(Scopes.ReadRockets)]
    public sealed record Request(RocketId Id) : IRequest<Result>;

    public readonly union Result(RocketModel, NotFound, Unauthorized, Forbidden);
}
```

The rule belongs to the request, so it holds over HTTP, gRPC and GraphQL, on a page and in a worker. A response needs the `Unauthorized` and
`Forbidden` cases, or `Problem`, and the build says where they are missing.

**A library states the rules of its own requests.** The applications that use it can't add one, and they are told about each request it left open.

- **`[RequireSignedIn]` is not your application's default policy.** It asks for a signed-in user and nothing more. If your default policy asks for
  more, such as a verified email address, `[RequireSignedIn]` doesn't.
- **A requirement of your own goes into a named policy**, and the request names it. The mediator reads no other attribute:

    ```csharp
    builder.Services.AddAuthorizationBuilder().AddPolicy("Crew", policy => policy.RequireClaim("crew"));
    ```

    ```csharp
    [RequirePolicy("Crew")]
    public sealed record Request(RocketId Id) : IRequest<Result>;
    ```

## Sign users in

### An API

An API reads a token. Nothing in this is LaunchPad's:

```csharp title="Program.cs"
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorization();
```

```csharp
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
```

For development, `dotnet user-jwts` makes tokens with the scopes you name:

```bash
dotnet user-jwts create --name alice --scope rockets:read --scope rockets:write
```

LaunchPad reads the scopes from the token's `scope` or `scp` claim. An issuer that gives services roles instead of scopes needs a list that says what
a role stands for:

```csharp
builder.Services.Configure<AccessRuleOptions>(options => options.RoleScopes.Add("Rockets.Operator", Scopes.ReadRockets, Scopes.WriteRockets));
```

:::danger[Some issuers leave the scope claim out]
The list counts for every caller without a scope claim. If a client asks for no scope, some issuers send a token without that claim, and then
**a user's token without scopes may do everything the user's roles stand for**. Find out what your issuer does first, and don't use the list if it does
that and your users have the listed roles.
:::

### Pages and Blazor Server

A site signs in with a cookie. **The cookie has the claims your application puts there, and that is rarely a `scope`.** A user who signed in with
OpenID Connect would be refused everywhere. Add the scopes when the user signs in:

```csharp
builder.Services
       .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
       .AddCookie(options =>
        {
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = false;
            options.Events.OnSigningIn = context =>
            {
                if (context.Principal is { Identity: ClaimsIdentity user } && user.HasClaim("department", "launches"))
                {
                    user.AddClaim(new Claim("scope", $"{Scopes.ReadRockets} {Scopes.WriteRockets}"));
                }

                return Task.CompletedTask;
            };
        });
```

The scopes are as old as the sign-in: a user who loses a right keeps it until they sign in again. **Turn `SlidingExpiration` off**, as above. It is on by
default and makes the cookie of an active user longer again and again, with the same claims, so that user might never sign in again. Where eight hours are too long, look
the right up in a policy, or in the cookie's `OnValidatePrincipal` event.

A Blazor Server page stays open, and **ASP.NET Core reads its user once, when the page connects**. Register a provider that looks again, or a tab that nobody
closes keeps a user you have locked out:

```csharp title="SignInRevalidation.cs"
internal sealed class SignInRevalidation(ILoggerFactory loggers, IServiceScopeFactory scopes) : RevalidatingServerAuthenticationStateProvider(loggers)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(5);

    protected override async Task<bool> ValidateAuthenticationStateAsync(AuthenticationState state, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<Accounts>().IsActive(state.User, cancellationToken);
    }
}
```

```csharp
builder.Services.AddScoped<AuthenticationStateProvider, SignInRevalidation>();
```

When it answers `false`, the session has no user from then on. End the cookie as well: a reload, or a browser that
reconnects, brings back the user of the cookie.

A refusal reaches a page as a case of the response. ASP.NET Core reads no authorization attribute on the handler methods of a Razor Page, so the page
sends the visitor on itself. The method is an extension because `PageModel` has a method named `Unauthorized`, which hides the case of that name:

```csharp title="RefusalExtensions.cs"
internal static class RefusalExtensions
{
    public static IActionResult? Refusal(this PageModel page, Problem problem) =>
        problem switch
        {
            Unauthorized => page.Challenge(),
            Forbidden => page.Forbid(),
            _ => null,
        };
}
```

## Name what works without a user

A background service has no user, and its requests are refused until it says which service it is and what that one may do:

```csharp title="Worker.cs"
private static readonly ServiceIdentity Identity = new("sample-worker", Scopes.ReadRockets);

await using var scope = scopeFactory.CreateAsyncScope(Identity);
var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ListRockets.Request(null), stoppingToken);
```

Three things about service scopes surprise people:

- **A scope your code opens has no caller**, also within a request of a signed-in user. Open it with `CreateAsyncScopeWithCallerOf(services)` to
  take the user along, or with a service identity.
- **A service must not need the caller in its constructor.** It is made before the rule is checked, so one that throws without a user turns a refusal into
  an error, and one that remembers the user may remember nobody. Ask in the method that needs to know.
- **A function that a user calls isn't background work.** An Azure Function with an HTTP trigger that opens its scope with a service identity
  gives each caller, anonymous ones too, the rights of the service. It needs an `ICallerProvider` that says who the user of the call is. The identity is for
  timers and queues.

## Rules about the data

A rule on a request sees the caller and not the data. "Only the owner may rename it" needs the rocket's owner, so the handler checks it. It asks
`ICallerProvider` who the caller is:

```csharp title="CallerExtensions.cs"
public static class CallerExtensions
{
    // The ID of the signed-in caller, or null where there is none.
    public static async ValueTask<string?> GetUserIdAsync(this ICallerProvider callers, CancellationToken cancellationToken) =>
        ( await callers.GetCallerAsync(cancellationToken) )?.Identity is ClaimsIdentity { IsAuthenticated: true } user
            ? ( user.FindFirst(ClaimTypes.NameIdentifier) ?? user.FindFirst("sub") )?.Value
            : null;
}
```

An **owner rule** comes before the handler changes anything:

```csharp title="RenamePayload.cs"
private static async ValueTask<Result> Handle(Request request, Payloads payloads, ICallerProvider callers, CancellationToken cancellationToken)
{
    var userId = await callers.GetUserIdAsync(cancellationToken);
    // Somebody else's payload is not there: a Forbidden would say that it exists.
    return userId is not null && payloads.TryGetValue(request.Id, out var payload) && payload.OwnerId == userId
        ? payloads[request.Id] = payload with { Name = request.Name }
        : new NotFound($"Payload {request.Id} was not found");
}
```

Answer `Forbidden` where everybody may know that it exists. The scope stays on the request: the owner of a payload still needs `payloads:write`.

A **list** needs the same rule as a filter:

```csharp title="ListPayloads.cs"
private static async ValueTask<Result> Handle(Request request, Payloads payloads, ICallerProvider callers, CancellationToken cancellationToken)
{
    // Without a user there is no list. A filter that is left out in that case would show everything.
    return await callers.GetUserIdAsync(cancellationToken) is { } userId
        ? payloads.Values.Where(payload => payload.OwnerId == userId).OrderBy(payload => payload.Name).ToArray()
        : new Forbidden("Only a user has payloads");
}
```

**Nothing tells you about a filter you forgot.** Write a test for each list, with two users who each have something.

- An ID is unique for its issuer only. If you accept tokens of several, store the issuer with the owner.
- A service identity has an ID too, `service:` and its name. It owns nothing, so the list is empty for it. Give a service that needs everything a request
  of its own, with another scope.
- LaunchPad's `ICallerProvider` answers with the caller the rules were asked about. **One of your own isn't told about a service identity**: in a scope that was
  opened with one, the rules see the service and your provider answers as it always does.
- ASP.NET Core applications have an `ICallerProvider`. In a worker without one, a handler that takes it can't be made: register
  [one of yours](../../concepts/authorization/#who-the-caller-is), or keep such requests out of the worker.

## What no rule sees

The rules hold for requests the mediator gets. These don't pass it, or go past a rule after it was asked.

**Endpoints without a request**: files, health checks and endpoints you write yourself. A fallback policy guards all that say nothing of their own, so a
new endpoint is closed until you open it:

```csharp
builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

app.MapHealthChecks("/health").AllowAnonymous();
```

Files that `UseStaticFiles()` serves before `UseAuthorization()` are open, whatever the fallback policy says.

**Code that reads the database itself**: a page with a `DbContext`, or a GraphQL field that returns an `IQueryable`. Guard the field with HotChocolate's
own attribute, from the package `HotChocolate.AspNetCore.Authorization`. It asks a policy:

```csharp title="Program.cs"
builder.Services
       .AddAuthorizationBuilder()
       .AddPolicy("ReadsDatabase", policy => policy.AddRequirements([.. new RequireScopeAttribute(Scopes.ReadRockets, Scopes.ReadLaunchRecords).GetRequirements()]));
builder.Services.AddGraphQLServer().AddAuthorization();
```

```csharp title="QueryType.cs"
[Authorize("ReadsDatabase")]
[UseProjection]
[UseFiltering]
public IQueryable<Rocket> Rockets(RocketDbContext context) => context.Rockets;
```

The policy asks for both scopes because **a client can select, filter and sort by whatever the entity leads to**. A rocket has its launches here, so
`rockets:read` alone would show them to someone who may not read them.

**A stored answer.** The second request with an [idempotency key](../api-generators/#idempotency) gets the first one's answer, for 24 hours by default. The rule
on the request is asked again, and the owner rule in the handler isn't, as the handler doesn't run. Shorten `IdempotencyOptions.Expiration`
if someone who lost an object may not see its last answer.

**What you cache.** An answer in output caching or `HybridCache` goes to everybody who has its key. Put the user's ID in the key of anything that depends on the
user, or don't cache it.

**A long connection keeps its user.** A stream, server-sent events, a SignalR connection and a GraphQL subscription are checked when they begin. Close the
connection when the sign-in ends: SignalR does so with `CloseOnAuthenticationExpiration`, and you can limit how long any other stream runs.

**A behavior you put before the check** sees requests that will be refused, and can answer them. The build warns about it (LPAD6007). Turn the warning off only for a
behavior that answers nobody, such as one that measures time.

**An `IAuthorizationPolicyProvider` of your own** that makes a policy for any name also makes one for a name that is misspelled. Answer null for a name
you don't know, and the request is refused.

## Prove it

Most mistakes are build errors. **Let CI build each application with its analyzers on**, at least once: a build with `RunAnalyzers=false` or
`RunAnalyzersDuringBuild=false` reports none of them.

One test shows that no request is open, by sending each as nobody and as a user without scopes. The one of the samples
([`AccessTests`](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/sample/test/Sample.Core.Tests/AccessTests.cs)) finds the requests by reflection, so a new one is in it from
the start. Endpoints, owner rules and lists need tests of their own: the web samples have one that calls their endpoints and lists those anyone may open.

## See it run

The API samples take a token that `dotnet user-jwts` makes. `Sample.Pages` and `Sample.BlazorServer` have a page in Development on which you sign in with any
name, as one who may change rockets or may only read them. `Sample.BlazorWasm` has a box for the token and sends it to the rockets only, and
`Sample.Worker` is a service with a name.
[Contributing](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/CONTRIBUTING.md#signing-in-to-the-samples) has the commands.
