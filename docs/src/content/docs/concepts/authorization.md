---
title: Authorization
description: A request states who may send it, and LaunchPad checks that in the mediator, before validation and before a stored answer is replayed, however the request arrives.
---

With `Rocket.Surgery.LaunchPad.Authorization` a [Keryx](https://github.com/RocketSurgeonsGuild/Keryx) request carries its own **access
rules**. LaunchPad checks them in the mediator, so they hold however the request arrives: over HTTP, gRPC or GraphQL, from a worker, or
from another handler. A request that states nothing is a build error, and is refused if it is sent anyway.

:::note[In progress]
The package is being built ([#3324](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3324)). This page describes what works.
The [settings of an operation](../../guides/api-generators/#authorization) work without this package.
:::

[Decide who may do what](../../guides/authorization/) takes an application there step by step.

The package is opt-in. Reference it in the projects that declare requests, and in the application:

```xml
<PackageReference Include="Rocket.Surgery.LaunchPad.Authorization" Version="1.0.0" />
```

To an ASP.NET Core application that references it the [LaunchPad SDK](../launchpad-sdk/) adds
`Rocket.Surgery.LaunchPad.Authorization.AspNetCore`, which says who the caller is ([below](#aspnet-core)), and to one that also references HotChocolate
`Rocket.Surgery.LaunchPad.Authorization.HotChocolate` ([below](#graphql)). An application that gets the rules only through a library doesn't get these
packages, so no user is signed in and the requests with a rule are refused. The warning LPAD6011 says so where the
library doesn't bring the ASP.NET Core package either. Reference `Rocket.Surgery.LaunchPad.Authorization.AspNetCore` in the application itself, and the SDK adds the
one for HotChocolate. If the library brings that package, nothing warns of the one for HotChocolate that is missing.

The package uses ASP.NET Core's policies, requirements and handlers without the ASP.NET Core shared framework, so a worker or a console application can use
it too. It supports native AOT.

## Stating who may send a request

```csharp
using Rocket.Surgery.LaunchPad.Authorization;

public static partial class LaunchRocket
{
    [RequireScope("rockets:write")]
    public sealed record Request(Guid Id) : IRequest<Result>;

    public readonly union Result(RocketModel, NotFound, Unauthorized, Forbidden);

    private static Result Handle(Request request, Rockets rockets) => rockets.Launch(request.Id);
}
```

| Attribute                     | Who may send the request                                         |
| ----------------------------- | ---------------------------------------------------------------- |
| `[RequireScope("a", "b")]`    | a caller with every scope it names                               |
| `[RequireAnyScope("a", "b")]` | a caller with at least one of them                               |
| `[RequirePolicy("Name")]`     | a caller who passes the policy of that name                      |
| `[RequireSignedIn]`           | any signed-in caller. It isn't ASP.NET Core's default policy     |
| `[AllowAnonymousRequest]`     | anyone, signed in or not. It is ignored beside one of the others |

- **Every rule has to pass**, where a request has more than one. A rule on a base class counts for each request derived from it.
- **`[AllowAnonymousRequest]` isn't inherited.** Each open request says so itself.
- **A caller who isn't signed in is refused before any policy runs**, whatever claims come with them.
- **A policy sees the caller and nothing else.** It gets no resource, so one that expects an `HttpContext` never passes. One that names
  authentication schemes refuses the request, since the mediator can't sign anyone in: that policy belongs on the
  [operation](../../guides/api-generators/#authorization).
- **Other authorization attributes refuse the request**: ASP.NET Core's `[Authorize]` and `[AllowAnonymous]`, and any attribute of your own that
  implements `IAuthorizeData`, `IAuthorizationRequirementData` or `IAllowAnonymous`. The mediator wouldn't check them, and nobody would
  notice. Put your requirement in a policy and name it with `[RequirePolicy]`.
- **An authorization attribute on a class around the request refuses it too.** It looks like a rule and isn't one. One on a separate handler
  class, on an interface, or one that implements none of those three, such as HotChocolate's `[Authorize]`, can't be seen when the request is
  sent: put the rule on the request.

The [build reports](#what-the-build-reports) most of these mistakes.

Policies are added as in any ASP.NET Core application, with `AddAuthorizationCore()` or `AddAuthorization()`:

```csharp
services.AddAuthorizationCore(options => options.AddPolicy("Crew", policy => policy.RequireClaim("crew")));
```

A policy gets the whole caller, as in ASP.NET Core, also what a claims transformation adds in an identity without an authentication type. Scopes and
roles count only from identities that are authenticated.

An `IAuthorizationHandler` of yours counts for access rules as well. One that lets administrators pass every requirement does so here too.

A library that declares requests references the package and states their rules. An application can't state a rule for a library's request.

Don't set `PrivateAssets` on that reference. It hides the package from the applications that use the library, and then nobody asks the library's
rules. A library that does it doesn't build (`LPADAUTH0001`).

## Scopes and roles

A caller's scopes are the values of the claims `scope`, `scp` and `http://schemas.microsoft.com/identity/claims/scope`, the name ASP.NET Core
gives `scp`. Each value is split at spaces, and scopes are compared exactly.

Some token issuers give a service roles and no scopes. An application can say which scopes a role stands for:

```csharp
services.Configure<AccessRuleOptions>(options => options.RoleScopes.Add("Rockets.Operator", "rockets:read", "rockets:write"));
```

:::danger[Know what your issuer does before you use this list]
The list counts only for a caller without any scope claim. Some issuers leave that claim out when a client asked for no scope, and then **a
user's token without scopes has everything the user's roles stand for**. Don't use the list where your issuer does that and your users have
the listed roles.
:::

The list is empty by default, and then a role stands for nothing.

## Who the caller is

An `ICallerProvider` says who the caller of its service scope is. In [ASP.NET Core](#aspnet-core) there is one already. Elsewhere, register
yours as a scoped service:

```csharp
public sealed class JobCaller : ICallerProvider, IDisposable
{
    private ClaimsPrincipal? _user;

    public void SignIn(ClaimsPrincipal user) => _user = user;

    public ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken) => new(_user);

    // A caller ends with its scope.
    public void Dispose() => _user = null;
}

services.AddScoped<JobCaller>();
services.AddScoped<ICallerProvider>(provider => provider.GetRequiredService<JobCaller>());
```

- It is asked for **every** request, and nothing is remembered. A caller who loses a scope is refused at the next request.
- Register it with `AddScoped`, not `TryAddScoped`: LaunchPad registers one that knows only a [service identity](#background-work).
- Without one of yours there is no user, and only requests with `[AllowAnonymousRequest]` and those of a service identity run.
- It answers for its own scope. Don't take the caller from `IHttpContextAccessor` or anything else that flows with the call: that can be
  another user's.
- A caller ends with the service scope. A mediator that is used after its scope was disposed has none, and neither has a mediator a
  singleton holds, which belongs to no scope.
- A request can't be sent while `ExecutionContext.SuppressFlow()` is in effect. It fails, since its caller could be mixed up with another's.
- A handler that opens a service scope of its own has no caller in it. The requests it sends there are refused, unless they are open or the
  scope was [opened with the caller](#a-service-scope-of-your-own).

:::caution[A service's constructor can't depend on the caller]
Keryx creates what the handler and the behaviors of a request inject **before** the check runs. A service whose constructor throws without a
user makes a request fail with that exception, for a caller who should have got an `Unauthorized`. One that keeps the user in its constructor
may keep nobody. Ask for the caller in the method that needs it.
:::

### A service scope of your own

Work that needs a service scope of its own, such as a second `DbContext`, takes the caller along by saying so:

```csharp
private static async ValueTask<Result> Handle(Request request, IServiceProvider services, IServiceScopeFactory scopes, CancellationToken cancellationToken)
{
    await using var scope = scopes.CreateAsyncScopeWithCallerOf(services);
    return await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SaveLaunch.Request(request.Id), cancellationToken);
}
```

The new scope asks the other one each time who the caller is. **It has no caller any more once either of them is disposed**, so work that goes on
after an HTTP request was answered doesn't run as the request's user.

### Background work

Code without a user, such as a hosted service or a timer, is nobody, and its guarded requests are refused. It says which service it is when it
opens the service scope:

```csharp
public sealed class LaunchWatcher(IServiceScopeFactory scopes) : BackgroundService
{
    private static readonly ServiceIdentity Identity = new("launch-watcher", "rockets:read");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await using var scope = scopes.CreateAsyncScope(Identity);
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ListRockets.Request(), stoppingToken);
        }
    }
}
```

- **It has the scopes you name** and nothing else. A policy sees them as a `scope` claim, and sees the `Claims` you add to the identity. A role
  among those stands for no scope.
- **LaunchPad never uses one by itself.** A request that lost its user is refused and doesn't turn into the service's.
- **It belongs to the scope that was opened with it.** A scope that exists can't be given one, a scope opened within this one has none, and once the scope is
  disposed a mediator that somebody kept is nobody's.
- **A service that injects `ICallerProvider` sees it**, in a worker and in ASP.NET Core. A provider of your own isn't told, so it answers as it would without one.
- **It comes before every `ICallerProvider`**, so within an HTTP request the scope is the service's and not the user's. That is how a handler
  does more than its user may.
- **The handler of a received event** has one when its request [names it](../events/#who-a-handler-is) with `[RunAsServiceIdentity]`.
- **The log shows it** as `service:launch-watcher`. Nothing verifies the name: it is your own code speaking for itself.

:::danger[Not for a call that comes from outside]
A service identity gives whoever sets off the work the rights of the service. In a function that a user calls over HTTP, that is every caller,
anonymous ones too. Read the user there with an `ICallerProvider`, and name a service only for timers, queues and work of your own.
:::

## ASP.NET Core

`Rocket.Surgery.LaunchPad.Authorization.AspNetCore` registers an `ICallerProvider` for everything a web application does. Its Joint does all of
it, and the application calls `AddAuthentication()` as ever. A provider the application registers itself is kept.

| The request is sent                                       | The caller                                                            |
| --------------------------------------------------------- | --------------------------------------------------------------------- |
| while an HTTP request is handled, gRPC and pages included | the user of the request                                               |
| in an interactive Blazor Server session                   | the user its `AuthenticationStateProvider` names, asked each time     |
| in a method of your own SignalR hub                       | the user who opened the connection                                    |
| in a service scope your code opened                       | nobody, unless it was [opened with one](#a-service-scope-of-your-own) |
| by a background service                                   | nobody, unless its scope [names a service](#background-work)          |
| by a singleton                                            | nobody                                                                |

- **The `HttpContext` counts only in the scope of its own request.** One that is merely around can be somebody else's: when Alice's click makes
  Bob's page send a request, that page still sends it as Bob.
- **A component derived from `OwningComponentBase` has no caller.** Blazor opens a scope for it. Send its requests with the session's `ISender`, which
  `[Inject]` gives it, and not with one from `ScopedServices`.
- **A Blazor session is as current as its provider.** ASP.NET Core's own keeps the user of the connection that opened the session, or of the last
  one that reconnected to it. Register a `RevalidatingServerAuthenticationStateProvider` to sign out a user who lost their account or a role. When the
  browser reconnects, the user of its cookie counts again, so end the cookie as well.
- **The constructor of a hub has no caller**, and neither has its `OnAuthenticationRefreshedAsync`, for which SignalR runs no filter.
- **The caller ends with the scope**: with the answer to an HTTP request, the end of a session or the end of a call to a hub.

### Rules at an endpoint

The mediator refuses when the request is sent, which is after the body was read and whatever else the endpoint does first. An endpoint can ask
the same rules before that. The Minimal API endpoints, controller actions and gRPC methods that
[LaunchPad generates](../../guides/api-generators/#authorization) do so by themselves. On an endpoint you write, call `RequireAccessOf`:

```csharp
app.MapPost("/launches/{id}", (Guid id, ISender sender) => sender.Send(new LaunchRocket.Request(id))).RequireAccessOf<LaunchRocket.Request>();
```

On an action of a controller, or a method of a gRPC service or a SignalR hub, it is an attribute:

```csharp
[HttpPost("{id}")]
[RequireAccessOf<LaunchRocket.Request>]
public async Task<IActionResult> Launch(Guid id) => ...
```

- **Each one guards what it is on** and leaves the action or the method beside it alone. The extension also takes a group, a gRPC service or a hub, and
  guards all of it.
- **It is added to what else guards the endpoint**, `RequireAuthorization()` and the fallback policy included. A request that says
  `[AllowAnonymousRequest]` doesn't open an endpoint.
- **It doesn't ask ASP.NET Core's default policy.** If yours wants more than a sign-in, call `RequireAuthorization()` too.
- **A policy of the rule gets the endpoint's user and no resource**, as in the mediator.
- **A refusal in a hub method** reaches the client as SignalR's `HubException`.
- **On the handler method of a Razor Page the attribute does nothing**, as ASP.NET Core reads none there. Use the extension on `MapRazorPages()`, or
  leave it to the mediator.

**An application doesn't start** where ASP.NET Core would leave the rules of an endpoint out without a word. The error names the endpoints:

- one that allows anonymous callers as well, with `AllowAnonymous()` or `[AllowAnonymous]` on the endpoint, its method, its controller or a group
  around it;
- `MapFallbackToPage()` and `MapFallbackToController()`, which routing replaces with the page or the action. Put the rules on that one;
- an action in an application that uses `UseMvc()` without endpoint routing.

A call to such an endpoint fails if it was added after the start.

**A page that is shown by running the request again isn't guarded.** `UseExceptionHandler("/path")` and `UseStatusCodePagesWithReExecute("/path")` run the
endpoint at that path without asking its authorization, `RequireAuthorization()` included. The mediator still asks for each request it sends.

A caller who is refused at an endpoint gets the same answer as one the mediator refuses:

| Transport | Not signed in                                  | Not allowed                                     |
| --------- | ---------------------------------------------- | ----------------------------------------------- |
| HTTP      | 401, problem details with `case: Unauthorized` | 403, problem details with `case: Forbidden`     |
| gRPC      | `Unauthenticated`, with `case` in the trailers | `PermissionDenied`, with `case` in the trailers |

`WWW-Authenticate` names the scopes to ask for, as [RFC 6750](https://www.rfc-editor.org/rfc/rfc6750#section-3) says:
`Bearer scope="rockets:write"`, and `Bearer error="insufficient_scope", scope="rockets:write"` for a signed-in caller without them. Of a
`[RequireAnyScope]` it names the first. A caller who fails a policy gets no such header, since another scope wouldn't help.

The authentication scheme answers first. If it redirects to a sign-in page or writes a page of its own, that is the answer over HTTP, and its own
challenge stays. A gRPC client always gets the status. An application that registers its own `IAuthorizationMiddlewareResultHandler` keeps it, and
answers refusals itself.

## Event hosts

An [event host](../events/) over server-sent events or SignalR takes the same rules as a request. They are asked when a client connects:

```csharp
[EventHost(EventTransport.ServerSentEvents)]
[RequireScope("launches:read")]
[Sends<RocketLaunched>]
public static partial class LaunchEvents;
```

- **The host's project needs `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`**, in a library too, since the endpoint is all that guards the events. Without
  it the host gets no `Map{Host}()`, and the build says so (LPAD6010).
- **The rules are added to what the host asks without them.** It still asks the application's default policy, or its `Policy`, `Roles` and
  `AuthenticationSchemes`. A default policy that wants more than a sign-in holds for a host with `[RequireSignedIn]` as well.
- **A host has to say who may connect** (LPAD6012): with a rule, with one of those settings, or with `AllowAnonymous = true`. The hosts of the libraries you
  reference aren't reported.
- **A rule and `AllowAnonymous = true` don't go together** (LPAD4010), and `[AllowAnonymousRequest]` is for requests (LPAD4011). An application that maps a host with
  a rule in an anonymous group doesn't start.
- **They decide who may connect, not which events a client gets**, and a connection isn't checked again while it lasts.
- **The [AsyncAPI documents](../events/#asyncapi-documents) publish the scopes**, one entry in `security` for each set of scopes that is enough, in the security schemes your
  document declares: those of OAuth 2.0 and OpenID Connect if there are any. Without one it is a bearer token. A scheme that has no scopes in AsyncAPI gets
  them as `x-scopes`.

A host over Azure Service Bus takes no rules: the broker decides who may read from it and who may send to it. What a
[handler of a received event](../events/#who-a-handler-is) may do is said with `[RunAsServiceIdentity]`.

## GraphQL

HotChocolate opens service scopes of its own: one for each query field, for each operation over a WebSocket and for each event of a subscription.
A caller belongs to one scope, so without help nobody is the caller there. `Rocket.Surgery.LaunchPad.Authorization.HotChocolate` hands the caller of
the operation to all of them. The LaunchPad SDK adds it to a GraphQL server that references `Rocket.Surgery.LaunchPad.Authorization` or
`Rocket.Surgery.LaunchPad.Authorization.AspNetCore` itself. Without the SDK,
reference it in the application, beside the package for ASP.NET Core:

```xml
<PackageReference Include="Rocket.Surgery.LaunchPad.Authorization.HotChocolate" Version="1.0.0" />
```

| The request is sent                                   | The caller                                                                      |
| ----------------------------------------------------- | ------------------------------------------------------------------------------- |
| in a query or mutation over HTTP                      | the user of the HTTP request                                                    |
| in an operation over a WebSocket                      | the user who opened the connection                                              |
| when a subscription begins, and in each of its events | the user who began it, whoever caused the event                                 |
| in an operation your code executes                    | the caller of the service scope it was given with `SetServices(...)`, or nobody |

- **The mediator checks each field that sends a request.** A refusal is an error on that field with the code `UNAUTHENTICATED` or `FORBIDDEN`, whether
  it was a case of the response or an exception. As with any GraphQL error, a field that can't be null takes the whole result with it.
- **The user of a WebSocket is the `HttpContext.User` of its connection.** HotChocolate's `DefaultSocketSessionInterceptor` reads it for each
  operation. Derive yours from it, and set that user in `OnConnectAsync` if your clients send their token in the first message. One
  that overrides `OnRequestAsync` and doesn't call its base has no caller, and guarded requests are refused.
- **An `ICallerProvider` of your own decides here too.** It is asked in the scope of each operation, also over a WebSocket, and whom it names is the
  caller. Where it answers null there is no caller: the user of the connection doesn't take its place. One that wraps LaunchPad's gets that user from it.
- **A subscription keeps the user it began with**, also after their token expired. Close the connection to end it. An
  [event host](../events/#who-receives-an-event) does that itself.
- **A data loader with a service scope of its own has no caller**, and HotChocolate's `[DataLoader]` methods have one unless they say
  `ServiceScope = DataLoaderServiceScope.OriginalScope`. Set that on one that sends guarded requests.
- **Take `ISender` as a parameter of the field's method, not in the constructor of its class.** HotChocolate makes a resolver class once, with the
  services of the operation that needs it first, and keeps it for everyone. The caller answers only while their own operation runs, so such a
  class is refused for everyone else. Register the class as a scoped service if it needs the constructor.
- **For a schema with a name**, call `AddGraphQLServer("name").UseOperationCaller()`, from the namespace
  `Rocket.Surgery.LaunchPad.Authorization.HotChocolate`. The Joint does it for the application's default schema. Without it, operations over a
  WebSocket and events have no caller there.
- **A field that reads the database itself sends no request**, so no rule is asked. That is how most queries are written: guard those with
  HotChocolate's `[Authorize]`.

### What the schema says

A [generated mutation](../../guides/api-generators/#graphql-mutations) shows the rules of its request in HotChocolate's own directives:

```graphql
type Mutation {
    launchRocket(request: LaunchRocketRequest!): RocketModel! @requiresScopes(scopes: [["rockets:write"]])
    abortLaunch(request: AbortLaunchRequest!): RocketModel! @authenticated
}
```

`@requiresScopes` lists sets of scopes, and a caller needs every scope of one set. `[RequireScope("a")]` beside `[RequireAnyScope("b", "c")]` is
`[["a", "b"], ["a", "c"]]`. Rules that make more than 16 sets show the first 16. `[RequireSignedIn]` and `[RequirePolicy]` name no scopes and show
`@authenticated`, and an `[AllowAnonymousRequest]` shows nothing.

The directives describe the rules, for clients and for a gateway in front of the server. HotChocolate's server doesn't enforce them, the mediator does. A
policy beside a scope isn't shown, so a caller with the scopes can still be refused. A role that [stands for scopes](#scopes-and-roles) isn't shown either, so a gateway
would refuse a caller who has only the role. On a field you write yourself, add `[RequiresScopes("a")]` or
`[Authenticated]` from `HotChocolate.Types.Composite`.

## What the OpenAPI documents say

Each [generated HTTP operation](../../guides/api-generators/) lists the scopes of its request as security requirements:

```json
"/api/v1/rockets/{id}": {
    "put": {
        "security": [{ "Bearer": ["rockets:write"] }]
    }
}
```

A caller needs every scope of one requirement. The sets are those of [the GraphQL schema](#what-the-schema-says). `[RequireSignedIn]` and `[RequirePolicy]`
give a requirement without a scope, and an `[AllowAnonymousRequest]` none. If your document asks for a sign-in as a whole (`document.Security`), an operation
with `AllowAnonymous = true` says that anyone may call it. `[AllowAnonymousRequest]` alone doesn't, as your application may still ask for a sign-in at the
endpoint, with a fallback policy for example.

The requirements use the security scheme your application declares, as it does without LaunchPad:

```csharp
services.AddOpenApi("internal", options => options.AddDocumentTransformer((document, context, cancellationToken) =>
{
    document.AddComponent<IOpenApiSecurityScheme>("login", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OpenIdConnect,
        OpenIdConnectUrl = new Uri("https://login.example.com/.well-known/openid-configuration"),
    });
    return Task.CompletedTask;
}));
```

- **Without a scheme** the document gets a bearer token named `Bearer`.
- **With several**, those of OAuth 2.0 and OpenID Connect are used, as the scopes are theirs. If there is none of these, each scheme gets the
  requirements, and a caller may use any of them.
- **An operation with `AuthenticationSchemes`** gets the declared schemes of the same names, so give both the same name.
- **A requirement you write yourself** on an operation stays, and LaunchPad adds none to it. So only declare your scheme, as above: a transformer that
  also adds it to every operation leaves no room for the scopes.
- **An OpenAPI 3.0 document** lists scopes for OAuth 2.0 and OpenID Connect only. For another scheme it says that the caller must be signed in. Set the
  version in `OpenApiOptions.OpenApiVersion`: LaunchPad doesn't see one that only the build's `--openapi-version` names.
- **An endpoint you write yourself** has no requirement, also with `RequireAccessOf`. Add it in an operation transformer.
- The `Policy` and `Roles` of `[Operation<T>]` aren't listed. They add the 401 and the 403, as before.

As in the GraphQL schema, a policy beside a scope and a role that [stands for scopes](#scopes-and-roles) aren't shown.

## What a refused caller gets

| The request     | Not signed in                                    | Not allowed                     |
| --------------- | ------------------------------------------------ | ------------------------------- |
| has a response  | the `Unauthorized` case                          | the `Forbidden` case            |
| has no response | throws `NotAuthenticatedException`               | throws `NotAuthorizedException` |
| is a stream     | throws the same when its first item is asked for | throws the same                 |

The cases are those of the response, so a request with a rule answers with a union that has both `Unauthorized` and `Forbidden`, or with one
that has [`Problem`](../../guides/api-generators/), which then holds the one or the other. LaunchPad writes the `IAuthorizationRefusal<TResponse>` that makes the
case where the request is declared, and registers it. One you register yourself for a response replaces it. A response that can carry neither is
a build error (LPAD6002), and if it is built anyway, the refusal is thrown.

The check runs before every other behavior. A refused caller sees no validation error, and no answer that was stored for an
[idempotency key](../../guides/api-generators/#idempotency). Your own behaviors don't see a refused request either.

The answer doesn't say which rule failed. The log does, with the request, the rule and the caller's ID. It is written at information level, or at
error level where the application made a mistake: a request without a rule, a policy that doesn't exist, or an attribute nobody checks.

The counter `launchpad.authorization.refusals` has the request, the rule and the reason, and never the caller. Add the meter to
OpenTelemetry:

```csharp
services.AddOpenTelemetry().WithMetrics(metrics => metrics.AddMeter(AuthorizationInstrumentation.Name));
```

| Reason                 | What it means                                                                        |
| ---------------------- | ------------------------------------------------------------------------------------ |
| `not_signed_in`        | there is no caller, or one who isn't signed in                                       |
| `rule_not_met`         | the caller doesn't meet the rule. A requirement that no handler knows ends here too  |
| `no_rule`              | the request states no rule                                                           |
| `foreign_attribute`    | the request has an authorization attribute that isn't LaunchPad's                    |
| `misplaced_rule`       | a class around the request has an authorization attribute                            |
| `policy_not_found`     | there is no policy of that name                                                      |
| `policy_with_schemes`  | the policy names authentication schemes                                              |
| `no_requirement`       | the policy asks for nothing                                                          |
| `not_delivered`        | the request is one that only LaunchPad delivers (`IDeliveredRequest`), and it didn't |
| `caller_already_given` | a received event was delivered in a service scope that has a caller already          |

## Stored answers

An answer that is stored for an [idempotency key](../../guides/api-generators/#idempotency) belongs to the caller the check used, for open requests
too. The package registers an `IIdempotencyScope` for that, in place of LaunchPad's own for ASP.NET Core.

| The caller         | Whose key it is                                                                                                                                                                      |
| ------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| a signed-in user   | the issuer of the ID, or the authentication type where the claim has none, the ID (the `NameIdentifier` claim, or else `sub`) and the client (`client_id`, `azp` or `appid`, if any) |
| a service identity | its name                                                                                                                                                                             |
| nobody signed in   | the operation's alone, so everyone who isn't signed in shares it                                                                                                                     |
| not known          | none: the request fails                                                                                                                                                              |

- **A signed-in caller without an ID can't use a key.** The request fails, since two such callers would get each other's answers. A client ID alone isn't
  enough, and a caller with several authenticated identities needs an ID in each. Some issuers leave `sub` out of the token a client gets for itself.
  Add the claim to that identity in an `IClaimsTransformation`, with the issuer of the token, or clients of two issuers would share their answers:
  `identity.AddClaim(new Claim("sub", client.Value, ClaimValueTypes.String, client.Issuer))`, where `client` is the `client_id` claim.
- **A service scope for which nothing says who the caller is can't use a key either.** That is a scope opened with `CreateScope()`, or any scope
  once it is disposed: there may be a user behind it. Open it with `CreateAsyncScopeWithCallerOf` or a service identity. A connection over a
  WebSocket whose HTTP request nobody signed in for is the same, unless it is a hub call or a Blazor session, which know their user. An
  `ICallerProvider` of yours answers null where it can't tell, and a `ClaimsPrincipal` without an authenticated identity where nobody is signed in.
- **A request that a handler sends in another service scope** is stored for the caller of that scope.
- **Tenants** that your issuer doesn't tell apart need an `IIdempotencyScope` of yours that names the tenant and the user. Register it with `AddSingleton`, and it replaces the package's.
- **A stored answer skips the handler**, and with it the rules in the handler. An `Unauthorized` or `Forbidden` that the handler answers itself isn't stored.

## What the build reports

LaunchPad's analyzer reports a request nobody guards, and rules that nobody asks, in every project that references the package. All of these are
errors, apart from the warnings LPAD6007, LPAD6011 and LPAD6013:

| ID       | What is wrong                                                                                                                                                     | Code fix                                         |
| -------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------ |
| LPAD6001 | A request has no access rule. An application is also told about the requests of the libraries it references                                                       | writes `[RequireScope("")]`, for you to fill in  |
| LPAD6002 | The response of a request with a rule can carry neither `Unauthorized` and `Forbidden` nor `Problem`                                                              | adds the missing cases to a union of your own    |
| LPAD6003 | A name that can't exist: a blank scope, policy or service, none at all, or a scope with white space                                                               |                                                  |
| LPAD6004 | An access rule or a `[RunAsServiceIdentity]` where nothing asks it, such as a rule on a notification, a received event, a handler or the class around the request | moves it to the request, where the class has one |
| LPAD6005 | A request that patches another one lacks a rule of that request, so a refused caller could learn whether the thing exists                                         | adds the missing rules                           |
| LPAD6006 | `[assembly: ExcludeBehavior(typeof(AuthorizationCheck))]` takes the check out                                                                                     | removes it                                       |
| LPAD6007 | Warning: a behavior runs before the check, so it sees requests that will be refused and could answer them                                                         |                                                  |
| LPAD6008 | An application doesn't have the package, and a library it references has requests with access rules                                                               |                                                  |
| LPAD6009 | `[AllowAnonymousRequest]` beside a rule                                                                                                                           |                                                  |
| LPAD6010 | An event host has an access rule, and its project doesn't have the package that asks it, `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`                      |                                                  |
| LPAD6011 | Warning: a web application has the package and not the one for ASP.NET Core, and no `ICallerProvider` in it or a library, so no user is signed in                 |                                                  |
| LPAD6012 | An event host over server-sent events or SignalR says nothing about who may connect                                                                               |                                                  |
| LPAD6013 | Warning: the rules make more than 16 sets of scopes, and the documents list the first 16                                                                          |                                                  |
| LPAD6014 | An authorization attribute that isn't LaunchPad's on a request, a base class of it, the class around it or its handler, or on a notification or its handler       |                                                  |

- **No code fix decides who may send a request.** The one for a missing rule leaves an error behind until you name the scope. None can be applied
  to a whole project at once, and `dotnet format` applies none of them.
- **An application without the package sees none of them**, except LPAD6008.
- An application is also told what its libraries leave open: LPAD6001, and LPAD6004, LPAD6007 and LPAD6014 where a library's request would run in spite of an attribute that
  looks like a rule. A build reports these, and not the editor while you type.
- On an [operation host](../../guides/api-generators/#authorization) LPAD1058 reports authorization attributes that do nothing, and on an [event host](../events/) LPAD4011 does, access rules on a host over Azure Service Bus included.

:::caution[Run the analyzers in CI]
A build with `RunAnalyzers=false` or `RunAnalyzersDuringBuild=false` reports none of this. Most of these mistakes only make LaunchPad refuse the
request, but some let it run: a package the application doesn't have, a behavior that answers before the check, and a rule on a separate
handler class. Let **at least one CI build of each application** run the analyzers.
:::

## The self test

When the host starts, before your hosted services do, the package sends three requests of its own through the mediator. (With
`ServicesStartConcurrently` they start at the same time.) If the check doesn't answer them, the
application **doesn't start**. That happens where an `[assembly: ExcludeBehavior(typeof(AuthorizationCheck))]` takes the check out, or where the
project that calls `AddKeryx()` was built without the package.

An application that never starts a host has no self test, and code that sends requests before `Run()` or `StartAsync()` is ahead of it. Neither does the self test notice a behavior of yours that is ordered before the
check and answers by itself.

## What stays with your application

The [guide](../../guides/authorization/#rules-about-the-data) has an example or an answer for each of these.

- **Rules about the data.** "Only the owner may edit" needs the data, so the handler checks it and answers `Forbidden` or `NotFound`.
- **Lists.** A handler that lists what a caller may see filters it. A filter that was forgotten gives no error.
- **Code without a request**, such as a page or a GraphQL field that reads the database itself.
- **Endpoints without a request**, such as health checks, files and those you write yourself.
- **A stored answer.** It skips the handler, and with it the rules in the handler.
- **What you cache** for one caller and then give another.
- **A stream or connection that is running.** The caller is checked when it begins.
- **A behavior you put before the check.**
- **A policy provider of your own** that makes a policy for any name, a misspelled one too.
- **The claims of a sign-in cookie.** It has a `scope` only if your application adds one.
