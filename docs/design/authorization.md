# Design: authorization

Status: designed 2026-12-28, part of LaunchPad 2.0. Nothing is built yet: the tickets are listed in [#3324](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3324). The decisions and their reasons are in [ADR-0022](../adr/0022-a-request-states-who-may-send-it.md). The trials the design rests on are [at the end](#what-the-trials-showed).

Names of types and diagnostics are the ones to build. Where a ticket finds a better one, it changes this document too.

## What an application writes

The access rule is on the request, and the two refusals are in its response:

```csharp
public static partial class LaunchRocket
{
    [RequireScope("rockets:write")]
    public sealed record Request(RocketId Id) : IRequest<Result>;

    public readonly union Result(RocketModel, NotFound, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, RocketDbContext db, CancellationToken cancellationToken) => ...;
}
```

Nothing in the handler or on the operation host repeats it. An application references `Rocket.Surgery.LaunchPad.Authorization`, and the LaunchPad SDK adds the packages for ASP.NET Core and HotChocolate.

| Attribute                     | Who may send the request                                 |
| ----------------------------- | -------------------------------------------------------- |
| `[RequireScope("a", "b")]`    | a caller with every scope it names                       |
| `[RequireAnyScope("a", "b")]` | a caller with at least one of them                       |
| `[RequirePolicy("Name")]`     | a caller who passes the ASP.NET Core policy of that name |
| `[RequireSignedIn]`           | any signed-in caller or service identity                 |
| `[AllowAnonymousRequest]`     | anyone. It can't be combined with the others             |

- Rules on one request are stacked, and all of them must pass. Any other "or" goes into a named policy.
- A rule on a base class applies to every request derived from it. `[AllowAnonymousRequest]` doesn't: each open request says so itself, or a new request could be open because of a base class nobody looked at. None of them can be put on an interface, since C# doesn't pass an interface's attributes on.
- Every rule but `[AllowAnonymousRequest]` needs a signed-in caller or a service identity. An anonymous caller is refused before any policy runs.
- A named policy on a request looks only at the caller. The check gives it no resource, so a policy that expects an `HttpContext` never passes. A policy that names authentication schemes belongs on `[Operation<T>]`: the mediator can't sign anyone in, so it refuses such a request and logs why.
- `[RequireScope("")]`, `[RequireScope()]`, a scope with a space in it and `[RequirePolicy("")]` are build errors, and the attributes' constructors throw. ASP.NET Core would read a blank policy name as its default policy, which is any signed-in user.
- ASP.NET Core's own `[Authorize]` and `[AllowAnonymous]` don't belong on a request. They are a build error there and refuse the request at run time, since `[Authorize(Roles = "Admin")]` beside `[RequireSignedIn]` would look like a rule and do nothing.

An application configures policies with `AddAuthorizationCore()` or `AddAuthorization()` as ever, and what a role stands for in one place:

```csharp
services.Configure<AccessRuleOptions>(options => options.RoleScopes.Add("Rockets.Operator", "rockets:read", "rockets:write"));
```

### Requests of a library

A library that declares requests references the package and states its rules, and every application that uses the library gets the check with it. For a library that states none, the application does, on its assembly:

```csharp
[assembly: RequestAccess(typeof(PurgeCache.Request), typeof(PurgeCacheAccess))]

[RequireScope("operations:purge")]
internal static class PurgeCacheAccess;
```

The library's rules and the application's are added together, so an application can tighten a library's rules and never loosen them. An `[AllowAnonymousRequest]` stated this way opens only a request that has no rule. Only the host itself may state this. In a library it is a build error and has no effect, so one library can't open another's requests.

### Background work

Code with no user names who it is when it opens a service scope:

```csharp
await using var scope = scopes.CreateAsyncScope(new ServiceIdentity("launch-watcher", "rockets:read"));
await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ListRockets.Request(), cancellationToken);
```

The handler of a received event already runs in a scope of its own, which it shares with the outbox and inbox, so its request names the identity:

```csharp
[RunAsServiceIdentity("payments", "orders:write")]
public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);
```

## Public types

In `Rocket.Surgery.LaunchPad.Authorization`:

| Type                                             | What it is                                                                                                                                                                                                                                                            |
| ------------------------------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `AccessRuleAttribute`                            | The abstract base of the four rules. Its constructor is `private protected` in 2.0. A rule is also Microsoft's `IAuthorizationRequirementData`, or `IAuthorizeData` for a policy, so ASP.NET Core reads it on an endpoint.                                            |
| the five attributes                              | On a class or struct. The rules are inherited and can be stacked (`AllowMultiple`, without which a derived rule would replace the base's). `[AllowAnonymousRequest]` is not an `AccessRuleAttribute`, and not ASP.NET Core's `IAllowAnonymous`: it opens no endpoint. |
| `RequestAccessAttribute`                         | Adds rules to a library's request, on the assembly of a host.                                                                                                                                                                                                         |
| `AuthorizationCheck`                             | The Keryx behavior: requests with a response, requests without one, and streams.                                                                                                                                                                                      |
| `ICallerProvider`                                | Who the caller of this service scope is now: `ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken)`. It is scoped and answers for its own scope only. One is registered; an application on a host LaunchPad doesn't know registers its own.                  |
| `ServiceIdentity`                                | A name and its scopes, and optionally more claims. `IServiceScopeFactory.CreateAsyncScope(ServiceIdentity)` and `CreateScope(ServiceIdentity)` open a scope that has it.                                                                                              |
| `RunAsServiceIdentityAttribute`                  | Names the service identity of a received event's handler.                                                                                                                                                                                                             |
| `CreateAsyncScopeWithCallerOf(IServiceProvider)` | Opens a scope that has the caller of another one, for work a request does in a scope of its own.                                                                                                                                                                      |
| `IAuthorizationRefusal<TResponse>`               | Makes the response of a refusal. The analyzer writes one for each response, where its requests are declared.                                                                                                                                                          |
| `AccessRuleOptions`                              | `RoleScopes`, the list of roles that stand for scopes. It is empty by default.                                                                                                                                                                                        |

In `Rocket.Surgery.LaunchPad.Foundation`: `NotAuthenticatedException` (401), beside `NotAuthorizedException` (403), and `IDeliveredRequest` and `IDeliveries`, by which [received events](#received-events) prove where they come from.

## Packages

| Package                                               | Depends on                                                             | What it adds                                                  |
| ----------------------------------------------------- | ---------------------------------------------------------------------- | ------------------------------------------------------------- |
| `Rocket.Surgery.LaunchPad.Authorization`              | Foundation, Keryx, the package `Microsoft.AspNetCore.Authorization`    | the attributes, the check, the service identity               |
| `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`   | the one above, LaunchPad.AspNetCore, the ASP.NET Core shared framework | the caller, the refusal at the endpoint, the OpenAPI security |
| `Rocket.Surgery.LaunchPad.Authorization.HotChocolate` | the first one, LaunchPad.HotChocolate                                  | the caller of a query resolver, and the directives            |

`Microsoft.AspNetCore.Authorization` is an ordinary package without the ASP.NET Core shared framework, so a worker or console application can use it. No other LaunchPad package depends on these three. The analyzers and generators are in LaunchPad's one analyzer assembly ([ADR-0004](../adr/0004-one-generator-assembly.md)) and do nothing where the package isn't referenced.

The SDK adds the ASP.NET Core package to a web application, and the HotChocolate package to one that has HotChocolate, where the project references `Rocket.Surgery.LaunchPad.Authorization` directly. A web application that has it only through a library gets LPAD6011, because without the ASP.NET Core package nobody is ever signed in.

## The check

For each request, before any other behavior:

1. A request that only LaunchPad delivers (`IDeliveredRequest`) runs if it was delivered in this service scope, and is refused if not. Its attributes aren't asked ([received events](#received-events)).
2. The rules are read from the request's type, and those the host states are added. They are kept for the application, not in a static field, which two applications in one process (tests) would share.
3. A request with no rule and no `[AllowAnonymousRequest]`, or with an attribute of ASP.NET Core's, is refused with `Forbidden`, and an error is logged that names it. `[AllowAnonymousRequest]` beside a rule is ignored. Alone, it lets the request run.
4. The caller is the service scope's: its service identity, or else what `ICallerProvider` says now. It is asked every time and never remembered, so a caller who changes within a scope is seen. One without an authenticated identity is refused with `Unauthorized`.
5. Each named policy is looked up. One that doesn't exist, has no requirement or names authentication schemes refuses the request with `Forbidden` and logs an error.
6. `IAuthorizationService` evaluates every requirement. If one isn't met, the request is refused with `Forbidden`.

An exception in any of this fails the request. The handler doesn't run.

**What it needs.** The host's generator writes `AddLaunchPadAuthorization()`, which a joint calls. It registers the rules the host states, also when there are none. Without it every request is refused, so a host that doesn't run LaunchPad's analyzer finds out with its first request.

**Its place.** The check is in Keryx's `Phase.Outermost` with the lowest order there is. A behavior gets in front of it only by naming a phase below zero, or the same order, and LPAD6007 warns about it, wherever the order is set: on the class, on its method, or on a behavior attached to one request. `RunsBefore` alone is an error of Keryx's own (KRX008). So an application's logging and metrics behaviors don't see refused requests, which LaunchPad logs and counts itself.

**What is read as a scope.** The values of the claims `scope`, `scp` and `http://schemas.microsoft.com/identity/claims/scope`, which is what ASP.NET Core makes of `scp`. Each is split at spaces and compared exactly. Only identities of the caller that are authenticated count. A caller without any of these claims has the scopes its roles stand for.

- A claim with an empty text counts as a scope claim. ASP.NET Core makes no claim of an empty JSON array (`"scope": []`), so that counts as none.
- **What the role list opens.** Some issuers leave the claim out when a client asked for no scope. A user's token without scopes then has everything the user's roles stand for. An application whose issuer does that, and whose users have the listed roles, shouldn't use the list. The guide says so beside its first example.
- A caller with several authenticated identities, such as a cookie and a token, has the scopes of all of them.

**An application's own `IAuthorizationHandler` counts.** One that lets administrators pass every requirement does so for access rules too, as it does everywhere in ASP.NET Core.

**The self test.** When the host starts, before it serves anything (`IHostedLifecycleService.StartingAsync`), the package sends three requests of its own through the mediator: one with a response, one without, and a stream, since Keryx composes each kind separately. The check answers them one way and their handlers another. If a handler's answer comes back, or the mediator doesn't know the request, the application stops with a message that says the check is not in its pipelines. An application without a mediator is left alone. The self test doesn't see a second mediator in the process, the order of behaviors, or an application that never starts a host.

**What is recorded.** Each refusal is logged with the request, the rule that failed and the caller's ID, and marks the current span. A counter, `launchpad.authorization.refusals`, has the request, the rule and the reason. It has no caller ID, which would make a time series for each user. A client learns neither the rule nor the reason, except the scopes it lacks, which the documents publish anyway.

## Where a request is checked, for each way it arrives

| It arrives                                          | At the endpoint                                                            | In the mediator         | The caller                                                   |
| --------------------------------------------------- | -------------------------------------------------------------------------- | ----------------------- | ------------------------------------------------------------ |
| Minimal API, generated                              | yes, before the request is read                                            | yes                     | `HttpContext.User`                                           |
| controller, generated                               | yes, before the request is read                                            | yes                     | `HttpContext.User`                                           |
| gRPC, generated, code-first or proto-first          | yes, before the message is read                                            | yes                     | `HttpContext.User`                                           |
| GraphQL, generated field                            | no: one HTTP request has many fields                                       | yes, each field         | `HttpContext.User`, handed to the scope of a query resolver  |
| an endpoint written by hand that sends it           | only with `RequireAccessOf<TRequest>()`, which the generated ones call too | yes                     | `HttpContext.User`                                           |
| Razor Pages and MVC views                           | as above                                                                   | yes                     | `HttpContext.User`                                           |
| Blazor Server, prerendering                         | no                                                                         | yes                     | `HttpContext.User`                                           |
| Blazor Server, interactive                          | no                                                                         | yes                     | the session's `AuthenticationStateProvider`, asked each time |
| a method of the application's own SignalR hub       | no                                                                         | yes                     | the user who opened the connection                           |
| a worker or console application                     | no                                                                         | yes                     | the service identity its scope was opened with, or none      |
| a received event                                    | no                                                                         | delivered, so it runs   | none is needed                                               |
| a request sent by a handler                         | no                                                                         | yes                     | the caller of the service scope it is sent in                |
| a request sent from a service scope the code opened | no                                                                         | yes                     | none, unless the scope was opened with one                   |
| a request sent by a singleton                       | no                                                                         | yes                     | none: its mediator belongs to no scope                       |
| a patch, through `HandlePatch`                      | for the patch request                                                      | yes, all three requests | the same caller                                              |

Other code can't call a handler around the mediator: it is private, and what Keryx generates to invoke one is internal and an error to use (KRX050). Code in the handler's own class can.

### The caller belongs to a service scope

Nothing about the caller is taken from the code that happens to run around the request. `HttpContext` and anything else that flows with the call can be somebody else's: when Alice's click changes a shared object that Bob's page listens to, Bob's page runs with Alice's `HttpContext`. [Trial 5](#5-the-caller-in-a-blazor-server-session) showed it.

So a service scope has a caller only in these cases:

- it is the scope of an HTTP request: the scoped `ICallerProvider` is the one `HttpContext.RequestServices` has. Then the caller is that request's `HttpContext.User`, whoever set it, so an operation's `AuthenticationSchemes` count;
- it is the scope of a Blazor session, which a `CircuitHandler` marks;
- it is the scope SignalR opens for a call to one of the application's hubs. A hub filter hands it the connection's user;
- it is the scope HotChocolate opens for a query resolver. HotChocolate's `IServiceScopeInitializer`, in LaunchPad's package for it, hands it the caller of the HTTP request;
- it was opened with a service identity, or with `CreateAsyncScopeWithCallerOf(services)`. The second asks the other scope each time, and has no caller once that one is disposed.

Any other scope has none, and its requests are refused. A component derived from `OwningComponentBase` and a loop that a request starts are examples. That is noticed the first time the code runs, and the fix is in the line that opens the scope.

### ASP.NET Core

- **`[AllowAnonymousRequest]` doesn't open an endpoint.** The request may be sent by anyone, but a fallback policy, or `RequireAuthorization()` on a group, still holds. `AllowAnonymous = true` on the operation opens the endpoint, as today. ASP.NET Core lets one `AllowAnonymous` win over every other setting, so an attribute in a contracts library must not add one.
- **`.AllowAnonymous()` on a group with a guarded endpoint** stops the application at startup. ASP.NET Core would turn the endpoint's authorization off without a word. `RequireAccessOf<TRequest>()`, and the same for an event host, looks for it when the endpoint is built.
- **`Policy`, `Roles` and `AuthenticationSchemes`** on the operation apply as well as the request's rules, at the endpoint only. They don't hold when the same request arrives another way, so a rule that must always hold goes on the request.
- **Missing middleware.** If `UseAuthorization()` doesn't run, ASP.NET Core fails the request. If `UseAuthentication()` doesn't run, nobody is signed in.

### Blazor Server

In an interactive session `HttpContext.User` is whoever opened the connection, or the user of whoever caused the current work. It is never used, because the session's scope isn't that of any HTTP request. The caller is what the session's own `AuthenticationStateProvider` says.

The answer is as current as that provider. ASP.NET Core's default one keeps the user of the start of the session. To end a session whose user was signed out or lost a role, the application registers a `RevalidatingServerAuthenticationStateProvider`, as the project template with Identity does. The guide says so.

### Received events

The receiving package sends each delivery as a `Received<TEvent>` request, which no user asked for. The broker's own access control decided who may send it. So it needs no rule, but it must not become a way in for anything else.

- `Received<TEvent>` implements the marker `IDeliveredRequest`, and `IDeliveries` says whether one was delivered. Both are in Foundation. The receiving package registers `IDeliveries` for the service scope of a delivery, and puts the one request it is about to send in it. Setting it is internal to that package.
- The check compares by reference. A request that is only equal, a copy made with `with`, the same request in another service scope, and one that an operation host or other code makes are all refused.
- Without the registration nothing is delivered, and the event is refused.
- An access rule or `[AllowAnonymousRequest]` on a type derived from `Received<TEvent>` is a build error, since neither is asked.
- An exception that says a caller was refused, thrown out of the handler, rejects the message. Any other exception means that it is delivered again, as before.

Neither package depends on the other. The handler has no caller of its own. `[RunAsServiceIdentity]` gives the delivery's scope one, which the check does when it lets the delivered request run. Without it, whatever guarded request the handler sends is refused.

### Server-sent events and SignalR

An event host is an endpoint, and takes the same attributes as a request, checked when a client connects. There is no mediator behind it, so the endpoint is all that guards it:

- With the package, a host over one of these two states a rule, or sets `Policy`, `Roles`, `AuthenticationSchemes` or `AllowAnonymous = true` on `[EventHost]`. A host in a referenced library does too.
- A rule together with `AllowAnonymous = true` is an error (LPAD4010, which today knows only the settings of `[EventHost]`). `[AllowAnonymousRequest]` on a host is one as well, as `AllowAnonymous` already says it.
- An `AllowAnonymous()` on the group the host is mapped in stops the application at startup, as for an operation.
- The rules decide who may connect, not which events a client gets. A connection isn't checked again while it lasts.
- The scopes are published in the AsyncAPI document. A Service Bus host takes no rules.

## How a request is refused

| The request                                                                                                        | How the mediator answers                                                                                |
| ------------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------- |
| has a response                                                                                                     | the `Unauthorized` or `Forbidden` case of it, or `Problem` holding one. LPAD6002 makes sure that it can |
| has a response that can't, because the error was suppressed or no `IAuthorizationRefusal<TResponse>` is registered | throws, as below                                                                                        |
| has no response                                                                                                    | throws `NotAuthenticatedException` or `NotAuthorizedException`                                          |
| is a stream                                                                                                        | throws the same when the first item is asked for, before the handler runs                               |

| Transport                  | Not signed in                                                         | Not allowed                                 |
| -------------------------- | --------------------------------------------------------------------- | ------------------------------------------- |
| HTTP, all servers          | 401, problem details with `case: Unauthorized`                        | 403, problem details with `case: Forbidden` |
| gRPC                       | `Unauthenticated`, `case` trailer                                     | `PermissionDenied`, `case` trailer          |
| GraphQL                    | an error with the code `UNAUTHENTICATED`                              | an error with the code `FORBIDDEN`          |
| Blazor, worker, code       | the union case, or the exception                                      | the union case, or the exception            |
| a received event's handler | the case is the handler's to answer; an exception rejects the message | the same                                    |

- **At the endpoint** the body is the same as the union case's, so a client can't tell which of the two refused it. The authentication scheme answers first. Where it leaves a 401 or 403 without a body, LaunchPad writes the body, and `WWW-Authenticate` names the scopes (`Bearer scope="rockets:write"`, with `error="insufficient_scope"` on a 403, as RFC 6750 says; a trailer over gRPC). A scheme that redirects to a sign-in page still does so for a page. Generated endpoints carry ASP.NET Core's `IApiEndpointMetadata`, for which cookie sign-in answers with a status instead.
- **A refusal in the mediator only**, behind an endpoint written by hand, has no `WWW-Authenticate`.
- An application that registers its own `IAuthorizationMiddlewareResultHandler` keeps it.

## What else in the pipeline changes

**Validation.** It runs after the check. A refused caller sees no validation error, and at the endpoint no 400, 422 or 428.

**Idempotency** ([ADR-0016](../adr/0016-idempotency-is-a-mediator-behavior.md)):

- The check runs first, so a stored answer is only replayed to a caller who may still send the request. A refusal by the check is never stored.
- The package replaces LaunchPad's own `IIdempotencyScope`, and leaves an application's alone, with one that names the caller the check used: the issuer, the user's ID and the client ID, each escaped before they are joined. The ID is the name identifier or `sub` claim, the issuer is that claim's `Issuer`, and the client is `client_id`, `azp` or `appid`. A service identity is named by its own name, in a form no user can have.
- The check hands the caller on with the call, in an `AsyncLocal` it sets around the rest of the pipeline. A field in the service scope would be shared by requests that run at the same time.
- An application with tenants that the issuer doesn't tell apart registers a scope of its own that names the tenant. Otherwise the same user and key get one tenant's answer in another.
- For a signed-in caller without an ID the request fails. Two such callers would otherwise get each other's answers. This holds for every request with a key, `[AllowAnonymousRequest]` ones included, since the scope doesn't know the request.
- A handler's own `Unauthorized` or `Forbidden` answer is not stored, so a caller who is given the right can send the request again with the same key. This changes Foundation, and so every application that uses idempotency keys.
- A replayed answer skips the handler, and with it the rules in the handler.

**Conditional GETs.** The handler runs before a 304 is answered, and the check before the handler, so a refused caller gets 401 or 403 and never a 304. The response of a GET whose request has an access rule carries `Cache-Control: private` unless something set the header. With an `[ETag]` member it is `private, no-cache`, as today.

**Streams.** The check runs when the first item is asked for, not when `Stream` is called. A stream isn't checked again while it runs.

**Notifications** are handled inside the process and have no caller of their own. An access rule on one is a build error. A handler of a notification that sends a request is checked like any other sender.

## The service identity

- It belongs to the service scope that was opened with it, for as long as that lasts. It can't be given to a scope that exists already. So it can't replace a user, and it can't end up on the application's root provider, where every singleton that sends a request would run as it.
- It isn't passed on. A scope opened within one that has a service identity has none.
- Code that has to do more than its user may opens a scope with an identity, which is easy to find in a review.
- It is a `ClaimsPrincipal` like any other, with a `scope` claim, so policies apply to it. In the log its ID is `service:launch-watcher`.
- LaunchPad doesn't verify the name. It is the application's own code speaking for itself.

**A host LaunchPad doesn't know**, such as Azure Functions or Blazor WebAssembly, has no `ICallerProvider`, so every request with a rule is refused. A function that a user calls over HTTP needs a provider that reads the user. A service identity there would give every caller the rights of the service, anonymous ones too. Only timers and queues name one. In the browser a check protects nothing, since the user controls the code.

## What is published

The rules are combined into alternatives. Each `[RequireScope]` adds its scopes to all of them, and each `[RequireAnyScope]` multiplies them. An alternative that contains another is dropped.

| Document | How                                                                                                                                                                                                                               |
| -------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| OpenAPI  | a security requirement for each alternative, in the application's own security scheme. If it declares none, LaunchPad declares a bearer token: a requirement of a scheme the document doesn't declare would read as "no security" |
| GraphQL  | HotChocolate's own `@requiresScopes`, whose argument is the alternatives, and `@authenticated`. They describe, and the mediator enforces                                                                                          |
| AsyncAPI | a security requirement on the operations of the event host                                                                                                                                                                        |
| gRPC     | nothing. There is no standard for scopes on a method                                                                                                                                                                              |

`[RequireSignedIn]` and a named policy publish only that the caller must be signed in. An `[AllowAnonymousRequest]` operation publishes no requirement. An operation's own `Policy` and `Roles` publish 401 and 403, as today.

## Diagnostics

The block LPAD6xxx is authorization's. All are errors unless they say otherwise.

| ID       | When                                                                                                                                                                                                | Code fix                                                                 |
| -------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------ |
| LPAD6001 | a request has no access rule: one of the project, or in a host, one of a referenced library                                                                                                         | writes `[RequireScope("")]`, which is LPAD6003 until someone fills it in |
| LPAD6002 | the response of a request with a rule can carry neither `Unauthorized` and `Forbidden` nor `Problem`                                                                                                | adds the cases                                                           |
| LPAD6003 | a scope or policy name that can't exist: none at all, blank, or a scope with white space                                                                                                            |                                                                          |
| LPAD6004 | an access rule, `[AllowAnonymousRequest]` or `[RunAsServiceIdentity]` where nothing asks it: on a notification, a received event, a Service Bus host, the class around a request, or any other type | moves it to the request, where the class has one                         |
| LPAD6005 | a patch request doesn't have every rule of its full request, so a refused caller could learn whether the thing exists                                                                               | adds the missing rules                                                   |
| LPAD6006 | the application excludes the check (`[assembly: ExcludeBehavior(typeof(AuthorizationCheck))]`)                                                                                                      | removes the exclusion                                                    |
| LPAD6007 | warning: a behavior is ordered before the check, so it could answer without it                                                                                                                      |                                                                          |
| LPAD6008 | a host has a request with access rules and doesn't have the package, so nothing would ask them                                                                                                      |                                                                          |
| LPAD6009 | `[AllowAnonymousRequest]` together with a rule, on the request or its base classes                                                                                                                  |                                                                          |
| LPAD6010 | `[assembly: RequestAccess]` in a library, for a request of the project itself, naming a type without rules, or opening a request that has some                                                      |                                                                          |
| LPAD6011 | warning: a web application has the authorization package and not the one for ASP.NET Core                                                                                                           |                                                                          |
| LPAD6012 | with the package, a server-sent event or SignalR host states nothing about who may connect, in the project or a referenced library                                                                  |                                                                          |
| LPAD6013 | warning: the rules make more than 16 alternatives. The first 16 are published, and each of them is enough                                                                                           |                                                                          |
| LPAD6014 | an authorization attribute of ASP.NET Core's on a request                                                                                                                                           |                                                                          |

- **No code fix decides who may send a request.** LPAD6001's leaves an error to fill in. That fix and LPAD6004's have no "fix all", so `dotnet format`, which this repository runs in a commit hook and in CI, never applies them.
- **Generated code is analyzed too.** A request declared in a `.razor` file must not be passed over.
- `AllowAnonymous = true` on an operation whose request has a rule gets an ID in the API generators' block.
- **Requests of a library** are found by looking at every type of the referenced assemblies that reference Keryx. These diagnostics have no place in the source, so they can be turned off only for the whole project. A request whose error is turned off is refused when it is sent.
- **LPAD6008 is found without the package**: the attribute's name and assembly can be read although its type can't be loaded. It is the one message an application without the package can get, and only for a library that does use it.
- **A library that references the package with `PrivateAssets`** hides it from its hosts. The package's build files make that an error in the library's own build, not a diagnostic that can be turned off.
- **A host that doesn't run LaunchPad's analyzer** gets no build errors. If it has the package, every request is refused ([what the check needs](#the-check)). If it has neither, nothing notices.
- A test project is a Keryx host too, so its own requests state a rule.

## What can go missing, and what happens then

| What is missing or wrong                                            | At build                              | At run time                                                               |
| ------------------------------------------------------------------- | ------------------------------------- | ------------------------------------------------------------------------- |
| the rule of a request                                               | LPAD6001                              | refused, logged as an error                                               |
| a policy, or its handler                                            |                                       | refused, logged as an error                                               |
| the host's generated registration                                   |                                       | every request is refused                                                  |
| the way to answer a refusal                                         | LPAD6002                              | refused with an exception instead of a case                               |
| the check, excluded                                                 | LPAD6006                              | the application doesn't start                                             |
| the check, in an application that never starts a host               | LPAD6006                              | **the request runs**                                                      |
| a behavior in front of the check that answers itself                | LPAD6007                              | **the request is answered**                                               |
| the package, in a host with guarded requests                        | LPAD6008, and an error in the library | **the request runs**                                                      |
| the ASP.NET Core or HotChocolate package                            | LPAD6011 for the first                | nobody is signed in, or no query is, and requests with a rule are refused |
| the caller of a request, a session or a scope                       |                                       | refused                                                                   |
| the registration that says an event was delivered                   |                                       | the event is refused and its message rejected                             |
| an operation's authorization at the endpoint                        |                                       | the mediator refuses                                                      |
| an event host's rule, turned off by an `AllowAnonymous()` around it | LPAD4010 on the host itself           | the application doesn't start                                             |

The three in bold are the ones only the build can see. Turning those diagnostics off is a decision to do without the check.

## What stays with the application

- **Rules about the data.** "Only the owner may edit" needs the data, so the handler checks it and answers `Forbidden`, or `NotFound` where the caller shouldn't learn that it exists.
- **List filters.** A handler that lists what a caller may see filters it. A forgotten filter gives no error.
- **Code that reads the database without a request**, such as a hand-written GraphQL query or a page with a `DbContext`.
- **Endpoints without a request**, such as health checks, static files and hand-written ones. The guide recommends ASP.NET Core's fallback policy for them.
- **A replayed idempotent answer**, which skips the handler's own rules for as long as the entry lives, 24 hours by default.
- **A behavior it orders before the check** on purpose.
- **Long connections.** A stream, a server-sent event stream, a SignalR connection, and GraphQL over a WebSocket keep the user they began with.
- **A policy provider of its own** that answers any name, which turns a misspelled policy into whatever it returns.
- **Which claims a sign-in cookie holds.** A page that signs in with OpenID Connect has no `scope` claim unless the application adds one, or lets its roles stand for scopes.
- **What it caches itself**, in output caching or `HybridCache`, for one caller and then gives another.

## Changes to earlier decisions

[ADR-0014](../adr/0014-a-stream-reports-a-failure-by-throwing.md), by [#3575](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3575):

- `NotAuthenticatedException` joins the table: HTTP 401, gRPC `Unauthenticated`, GraphQL `UNAUTHENTICATED`.
- The GraphQL code of `NotAuthorizedException` changes from `NOTAUTHORIZED` to `FORBIDDEN`, the code the `Forbidden` case has.
- Authorization joins validation as a reason to throw, for streams and for requests with no response.

[ADR-0016](../adr/0016-idempotency-is-a-mediator-behavior.md), by [#3582](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3582):

- "What is stored" no longer includes `Unauthorized` and `Forbidden`: those cases, any case with their status, and a `Problem` that is one of them. The key is released.
- "Scope" says that with the authorization package the caller is the issuer, the ID and the client, or the service identity, and that a signed-in caller without an ID is an error.
- Authorization runs before validation, and before a stored answer is looked up.

Neither ADR is changed before that, since both describe what LaunchPad does today.

## Ability rules after 2.0

An ability rule says what a caller may do to which data: "update a rocket whose `OwnerId` is mine". It can come in a package of its own without a change to what 2.0 ships:

- **On a request** it is one more attribute derived from `AccessRuleAttribute`, such as `[RequireAbility("update", typeof(Rocket))]`, stacked with the others. The constructor of the base opens for it, which breaks nobody. It asks what can be known before the data is loaded: whether the caller may update any rocket at all.
- **The check doesn't change.** The attribute gives a requirement and its package a handler, both Microsoft's types. Without the handler the requirement is never met, and the request is refused.
- **The build doesn't change.** Any attribute derived from the base counts as a rule for LPAD6001, and publishes "signed in" until a generator knows more.
- **On the data** it is something new for a handler to call, and for a query to filter with. 2.0 has nothing there that would have to change, and an owner rule written by hand goes on working beside it.
- **The caller** is the one of the same service scope, so a rule sees the user or the service identity that the check saw.

2.0 must therefore not close three things: `AccessRuleAttribute` stays a class that can be opened, analyzers treat an unknown rule as a rule, and the check hands requirements to `IAuthorizationService` instead of deciding by the attribute's type.

## What the trials showed

Run on 2026-12-28 with .NET 11.0.1, Keryx 0.2.2 and HotChocolate 16.8.3, as throwaway projects outside the repository.

### 1. A compiled Keryx behavior reaches the host

Yes. A `[GlobalBehavior]` in a package ran in a host that got the package through a library, for a project reference and for a packed library. It ran for requests with a response (a class, a nullable value, a struct request, a union), without one, and for streams. In `Phase.Outermost` with the lowest order it ran before the host's own behaviors there and in `Phase.Validation`, where LaunchPad's template is.

Ways it was lost or passed:

| What the host or library did                                         | Result                                                                                  |
| -------------------------------------------------------------------- | --------------------------------------------------------------------------------------- |
| `[assembly: ExcludeBehavior(...)]`                                   | builds without a warning, and no request is checked. The self test's request noticed it |
| a behavior with only `RunsBefore` the check                          | build error KRX008                                                                      |
| a behavior in `(Phase)(-1)`, or with the same order and `RunsBefore` | builds, and runs first                                                                  |
| a library references the package with `PrivateAssets="all"`          | builds without a warning, and a guarded request is answered without the check           |

The last one is why LPAD6008 exists, and why the package's build files look at how a library references it.

### 2. The host's build finds requests with no rule

Through Roslyn, from the assemblies the compiler gets. Looking at every type of the assemblies that reference Keryx found each request with its own and its base class's rules, for project and package references. For the library with the private reference the attributes were still there, by name, with their assembly missing. 1,007 requests among 5,025 types took 19 ms once warm and 0.7 s the first time in a cold process. It belongs in an analyzer that runs at the end of a compilation and not in a generator, which would do it on each edit.

Keryx's own manifest was not used: its format is Keryx's, and it lists handlers.

### 3. Microsoft's authorization types without ASP.NET Core

They work. A console application with only the package `Microsoft.AspNetCore.Authorization` 11.0.1 had `Microsoft.NETCore.App` as its one framework, and policies, requirements and handlers ran. Published with native AOT it gave no warnings and the same results. That included rules read from the attributes of a request and its base class, and the refusals for an unknown policy, a requirement without a handler and a policy that needs an `HttpContext`. A web application that references the package directly uses the shared framework's copy, and NuGet warns that the reference isn't needed (NU1510), so the ASP.NET Core package doesn't reference it.

### 4. A received event proves where it comes from

With an interface in a package both sides know, and no reference between them. The request the receiver sent was handled, also two at the same time. Refused were the same event sent by other code, an equal request, a copy made with `with`, the receiver's own request sent again from another scope, and every event when the registration was missing.

A marker on `Received<TEvent>` itself was not tried: `with` would copy it.

### 5. The caller in a Blazor Server session

Tried in a browser with cookie sign-in and a provider that revalidates each second. "Alice" opened a session and then lost her sign-in on the server:

| Asked from                        | `HttpContext.User` | the scope's own `AuthenticationStateProvider` | an `AsyncLocal` set by an inbound activity handler |
| --------------------------------- | ------------------ | --------------------------------------------- | -------------------------------------------------- |
| prerendering                      | alice              | alice                                         | none                                               |
| an event in the session, before   | alice              | alice                                         | alice                                              |
| an event in the session, after    | **alice**          | anonymous                                     | anonymous                                          |
| a new scope in the session, after | **alice**          | throws                                        | anonymous                                          |
| a timer in the session, after     | **alice**          | anonymous                                     | anonymous                                          |

The first draft of this design used the last column for a new scope. Then two sessions were open at the same time, and Bob's page reloaded because a shared object changed:

| Asked from Bob's session, after | `HttpContext.User` | the scope's own `AuthenticationStateProvider` | the `AsyncLocal` |
| ------------------------------- | ------------------ | --------------------------------------------- | ---------------- |
| Alice clicked in her session    | **alice**          | bob                                           | **alice**        |
| the same, from a new scope      | **alice**          | throws                                        | **alice**        |
| Alice sent an HTTP request      | **alice**          | bob                                           | none             |
| the same, from a new scope      | **alice**          | throws                                        | none             |

Only the scope's own provider was right each time. In every row of a session the scope of `HttpContext` was not the session's, so comparing the two leaves `HttpContext` out. With long polling there was no `HttpContext` at all, and the page stopped answering after the sign-in was lost, so that case was not seen.

The rule that came of it, that a caller belongs to a service scope, was then tried over HTTP. Minimal API, a controller and a GraphQL mutation had the caller without help. A GraphQL query resolver and a hub method had none until the scope initializer and the hub filter handed it to them. A scope opened by hand, and a hosted service that ran because of Alice's request, had none although `HttpContext` said alice. gRPC was not run.

### Also tried

- **An endpoint with a requirement in its metadata** answered 401 and 403 to a request with an unreadable body, and 400 only to a caller who was allowed. `AllowAnonymous()` on it turned that off, also inside a group with `RequireAuthorization()`, and without a word. A `Finally` convention on the endpoint that throws when it finds one kept the application from starting, for Minimal API, controllers and a hub, with the call on the group or after the endpoint.
- **ASP.NET Core's JWT handler** gave `scp` its long name, and put the token's issuer on every claim. It made no claim of an empty array.
- **A blank policy name** let any signed-in user in.
- **HotChocolate 16.8.3** has `@requiresScopes` and `@authenticated` with the alternatives this design publishes (read from its documentation, not run).

## The security review

A reviewer who had not seen the reasons behind it attacked the first draft on 2026-12-28. What it found and this document now answers: a session that ran as another user, a service identity on the root provider, event hosts opened by a group, code fixes that would have chosen a rule by themselves, ASP.NET Core's attributes on a request, blank policy names, an inherited `[AllowAnonymousRequest]`, and a self test that covered one kind of request of three. What can't be closed is under [what can go missing](#what-can-go-missing-and-what-happens-then) and [what stays with the application](#what-stays-with-the-application).
