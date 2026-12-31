# Design: authorization

Status: designed 2026-12-28, part of LaunchPad 2.0. The package `Rocket.Surgery.LaunchPad.Authorization` with the rules and the check in the mediator is built ([#3576](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3576)), and so is `Rocket.Surgery.LaunchPad.Authorization.AspNetCore` with the caller and the refusal at the endpoint ([#3578](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3578)), which the generated Minimal API, controller and gRPC servers ask ([#3579](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3579)), `Rocket.Surgery.LaunchPad.Authorization.HotChocolate` with the caller of a GraphQL field ([#3581](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3581)), and the service identity and the caller of an idempotency key ([#3582](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3582)), received events and event hosts ([#3583](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3583)), and what the SDK adds and LPAD6011 ([#3584](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3584)); the rest follows in the tickets listed in [#3324](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3324). The decisions and their reasons are in [ADR-0022](../adr/0022-a-request-states-who-may-send-it.md). The trials the design rests on are [at the end](#what-the-trials-showed).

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

| Attribute                     | Who may send the request                                                         |
| ----------------------------- | -------------------------------------------------------------------------------- |
| `[RequireScope("a", "b")]`    | a caller with every scope it names                                               |
| `[RequireAnyScope("a", "b")]` | a caller with at least one of them                                               |
| `[RequirePolicy("Name")]`     | a caller who passes the ASP.NET Core policy of that name                         |
| `[RequireSignedIn]`           | any signed-in caller or service identity. It isn't ASP.NET Core's default policy |
| `[AllowAnonymousRequest]`     | anyone. It can't be combined with the others                                     |

- Rules on one request are stacked, and all of them must pass. Any other "or" goes into a named policy.
- A rule on a base class applies to every request derived from it. `[AllowAnonymousRequest]` doesn't: each open request says so itself, or a new request could be open because of a base class nobody looked at. None of them can be put on an interface, since C# doesn't pass an interface's attributes on.
- Every rule but `[AllowAnonymousRequest]` needs a signed-in caller or a service identity. An anonymous caller is refused before any policy runs.
- A named policy on a request looks only at the caller. The check gives it no resource, so a policy that expects an `HttpContext` never passes. A policy that names authentication schemes belongs on `[Operation<T>]`: the mediator can't sign anyone in, so it refuses such a request and logs why.
- `[RequireScope("")]`, `[RequireScope()]`, a scope with a space in it and `[RequirePolicy("")]` are build errors, and the attributes' constructors throw. ASP.NET Core would read a blank policy name as its default policy, which is any signed-in user.
- Other authorization attributes don't belong on a request: ASP.NET Core's `[Authorize]` and `[AllowAnonymous]`, and any attribute of the application's own that implements `IAuthorizeData`, `IAuthorizationRequirementData` or `IAllowAnonymous`. They are a build error there and refuse the request at run time, since `[RequireTenantAdmin]` beside `[RequireSignedIn]` would look like a rule and do nothing. A requirement of the application's own goes into a named policy, for `[RequirePolicy]`.
- An application whose default policy asks for more than a sign-in, such as a tenant, gives that policy a name and uses `[RequirePolicy]`.

An application configures policies with `AddAuthorizationCore()` or `AddAuthorization()` as ever, and what a role stands for in one place:

```csharp
services.Configure<AccessRuleOptions>(options => options.RoleScopes.Add("Rockets.Operator", "rockets:read", "rockets:write"));
```

### Requests of a library

A library that declares requests references the package and states their rules, and every application that uses the library gets the check with it.

An application can't state a rule for a library's request. One without a rule is a build error in the application, and is refused. Turning the error off, which is possible only for the whole project, doesn't open the request. The library has to state its rule, and the two refusals in its response.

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

| Type                                             | What it is                                                                                                                                                                                                                                                                                                            |
| ------------------------------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `AccessRuleAttribute`                            | The abstract base of the four rules. Its constructor is `private protected` in 2.0. A rule is also Microsoft's `IAuthorizationRequirementData`, or `IAuthorizeData` for a policy, so ASP.NET Core reads it on an endpoint.                                                                                            |
| the five attributes                              | On a class or struct. The rules are inherited and can be stacked (`AllowMultiple`, without which a derived rule would replace the base's). `[AllowAnonymousRequest]` is not an `AccessRuleAttribute`, and not ASP.NET Core's `IAllowAnonymous`: it opens no endpoint.                                                 |
| `AuthorizationCheck`                             | The Keryx behavior: requests with a response, requests without one, and streams.                                                                                                                                                                                                                                      |
| `ICallerProvider`                                | Who the caller of this service scope is now: `ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken)`. It is scoped, answers for its own scope only, and answers nobody once the scope is disposed. The ASP.NET Core package registers one; an application on a host LaunchPad doesn't know registers its own. |
| `ServiceIdentity`                                | A name and its scopes, and optionally more claims. `IServiceScopeFactory.CreateAsyncScope(ServiceIdentity)` and `CreateScope(ServiceIdentity)` open a scope that has it.                                                                                                                                              |
| `RunAsServiceIdentityAttribute`                  | Names the service identity of a received event's handler.                                                                                                                                                                                                                                                             |
| `CreateAsyncScopeWithCallerOf(IServiceProvider)` | Opens a scope that has the caller of another one, for work a request does in a scope of its own.                                                                                                                                                                                                                      |
| `IAuthorizationRefusal<TResponse>`               | Makes the response of a refusal. The generator writes one for each response, where its requests are declared.                                                                                                                                                                                                         |
| `AccessRuleOptions`                              | `RoleScopes`, the list of roles that stand for scopes. It is empty by default.                                                                                                                                                                                                                                        |

In `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`: `[RequireAccessOf<TRequest>]` for a method, and the extension `RequireAccessOf<TRequest>()` for an endpoint. Both put the rules of the request on the endpoint.

In `Rocket.Surgery.LaunchPad.Foundation`: `NotAuthenticatedException` (401), beside `NotAuthorizedException` (403), and `IDeliveredRequest` and `IDeliveries`, by which [received events](#received-events) prove where they come from.

## Packages

| Package                                               | Depends on                                                             | What it adds                                      |
| ----------------------------------------------------- | ---------------------------------------------------------------------- | ------------------------------------------------- |
| `Rocket.Surgery.LaunchPad.Authorization`              | Foundation, Keryx, the package `Microsoft.AspNetCore.Authorization`    | the attributes, the check, the service identity   |
| `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`   | the one above, LaunchPad.AspNetCore, the ASP.NET Core shared framework | the caller, the refusal at the endpoint           |
| `Rocket.Surgery.LaunchPad.Authorization.HotChocolate` | the first one, LaunchPad.HotChocolate                                  | the caller of a GraphQL field, and the directives |

`Microsoft.AspNetCore.Authorization` is an ordinary package without the ASP.NET Core shared framework, so a worker or console application can use it. No other LaunchPad package depends on these three. The analyzers and generators are in LaunchPad's one analyzer assembly ([ADR-0004](../adr/0004-one-generator-assembly.md)) and do nothing where the package isn't referenced.

The SDK adds the ASP.NET Core package to a web application, and the HotChocolate package to one that has HotChocolate, where the project references `Rocket.Surgery.LaunchPad.Authorization` or the ASP.NET Core package directly. A web application that has it only through a library gets LPAD6011 where the ASP.NET Core package isn't there either, because without that nobody is ever signed in. Nothing warns where only the HotChocolate package is missing: its GraphQL queries are then refused. A web application is one that uses the Web SDK: one that only references the shared framework may be a worker, and a missed warning is better than a false one. An application with an `ICallerProvider` of its own, or of a library, gets none.

## The check

For each request, before any other behavior:

1. The caller is the service scope's: its service identity, or else what `ICallerProvider` says now. It is asked for every request and never remembered, so a caller who changes within a scope is seen. The check hands the caller on with the call, for [idempotency](#what-else-in-the-pipeline-changes).
2. A request that only LaunchPad delivers (`IDeliveredRequest`) runs if it was delivered in this service scope, and is refused if not. Its attributes aren't asked, and its caller is the service identity it names, or nobody ([received events](#received-events)).
3. The rules are read from the request's type and its base classes, once for each type.
4. A request with no rule and no `[AllowAnonymousRequest]`, or with an authorization attribute that isn't LaunchPad's, is refused with `Forbidden`, and an error is logged that names it. `[AllowAnonymousRequest]` beside a rule is ignored. Alone, it lets the request run, whoever the caller is and also when there is none, or no `ICallerProvider`.
5. An authorization attribute on a class around the request, LaunchPad's or not, refuses it with `Forbidden` and logs an error: it looks like a rule of the request, and nothing would ask it.
6. A caller without an authenticated identity is refused with `Unauthorized`.
7. Each named policy is looked up. One that doesn't exist, has no requirement or names authentication schemes refuses the request with `Forbidden` and logs an error.
8. `IAuthorizationService` evaluates every requirement. If one isn't met, the request is refused with `Forbidden`.

An exception in any of this fails the request. The handler doesn't run. A request sent while `ExecutionContext.SuppressFlow()` is in effect fails as well, since the caller the check hands on would get lost or be another request's.

**What it needs.** A joint compiled into the package registers its services. In an application that doesn't apply joints Keryx can't make the check, and every request fails.

**Its place.** The check is in Keryx's `Phase.Outermost` with the lowest order there is. A behavior gets in front of it only by naming a phase below zero, or the same order, and LPAD6007 warns about it, wherever the order is set: on the class, on its method, or on a behavior attached to one request. `RunsBefore` alone is an error of Keryx's own (KRX008). So an application's logging and metrics behaviors don't see refused requests, which LaunchPad logs and counts itself.

Keryx creates the services that the handler and the behaviors inject before the first behavior runs, so before the check. Their constructors must not need a caller: one that throws without a user turns a refusal into that exception, and one that remembers the caller remembers nobody. A service asks when it uses the caller. The guide says so.

The check's methods, and `IAuthorizationRefusal<TResponse>`, have no generic constraints beyond those Keryx asks for. Keryx leaves a behavior out of the pipeline of a request that doesn't fit its constraints, without a word: with `where TResponse : notnull` a request that answers `int?` would run unchecked.

**What is read as a scope.** The values of the claims `scope`, `scp` and `http://schemas.microsoft.com/identity/claims/scope`, which is what ASP.NET Core makes of `scp`. Each is split at spaces and compared exactly. Only identities of the caller that are authenticated count. A caller without any of these claims has the scopes its roles stand for; a claim of an identity that isn't authenticated gives no scope, but rules the roles out too.

A named policy gets the whole principal, as in ASP.NET Core: a claims transformation often adds an identity without an authentication type, and a policy must not mean one thing on an endpoint and another in the mediator.

- A claim with an empty text counts as a scope claim. ASP.NET Core makes no claim of an empty JSON array (`"scope": []`), so that counts as none.
- **What the role list opens.** Some issuers leave the claim out when a client asked for no scope. A user's token without scopes then has everything the user's roles stand for. An application whose issuer does that, and whose users have the listed roles, shouldn't use the list. The guide says so beside its first example.
- A caller with several authenticated identities, such as a cookie and a token, has the scopes of all of them.

**An application's own `IAuthorizationHandler` counts.** One that lets administrators pass every requirement does so for access rules too, as it does everywhere in ASP.NET Core.

**The self test.** When the host starts, before it serves anything (`IHostedLifecycleService.StartingAsync`) and before the application's own hosted services unless they start concurrently, the package sends three requests of its own through the mediator: one with a response, one without, and a stream, since Keryx composes each kind separately. All three are structs, and the response and the stream's items are `int?`, so that a constraint someone adds to the check later is noticed. The check answers them one way and their handlers another. If a handler's answer comes back, or the mediator doesn't know the request, the application stops with a message that says the check is not in its pipelines. An application without a mediator is left alone. The self test doesn't see a second mediator in the process, the order of behaviors, or an application that never starts a host.

**What is recorded.** Each refusal is logged with the request, the rule that failed and the caller's ID, and marks the current span. A counter, `launchpad.authorization.refusals`, has the request, the rule and the reason. It has no caller ID, which would make a time series for each user. `AuthorizationInstrumentation.Name` is the name of its meter, which an application adds to OpenTelemetry itself. A mistake of the application's is logged as an error, any other refusal as information. A client learns neither the rule nor the reason, except the scopes it lacks, which the documents publish anyway.

## Where a request is checked, for each way it arrives

| It arrives                                          | At the endpoint                                                                                                                   | In the mediator         | The caller                                                                                            |
| --------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------- | ----------------------- | ----------------------------------------------------------------------------------------------------- |
| Minimal API, generated                              | yes, before the request is read                                                                                                   | yes                     | `HttpContext.User`                                                                                    |
| controller, generated                               | yes, before the request is read, with `[RequireAccessOf<TRequest>]` on the action                                                 | yes                     | `HttpContext.User`                                                                                    |
| gRPC, generated, code-first or proto-first          | yes, before the message is read, with `[RequireAccessOf<TRequest>]` on the method                                                 | yes                     | `HttpContext.User`                                                                                    |
| GraphQL, generated field                            | no: one HTTP request has many fields                                                                                              | yes, each field         | `HttpContext.User`, handed to the scope of a query resolver; over a WebSocket, the user who opened it |
| an endpoint written by hand that sends it           | only with `RequireAccessOf<TRequest>()`, which generated Minimal API endpoints call too, or the attribute on the action or method | yes                     | `HttpContext.User`                                                                                    |
| Razor Pages and MVC views                           | as above                                                                                                                          | yes                     | `HttpContext.User`                                                                                    |
| Blazor Server, prerendering                         | no                                                                                                                                | yes                     | `HttpContext.User`                                                                                    |
| Blazor Server, interactive                          | no                                                                                                                                | yes                     | the session's `AuthenticationStateProvider`, asked each time                                          |
| a method of the application's own SignalR hub       | only with `[RequireAccessOf<TRequest>]` on the method, or the extension on the hub                                                | yes                     | the user who opened the connection                                                                    |
| a worker or console application                     | no                                                                                                                                | yes                     | the service identity its scope was opened with, or none                                               |
| a received event                                    | no                                                                                                                                | delivered, so it runs   | none is needed                                                                                        |
| a request sent by a handler                         | no                                                                                                                                | yes                     | the caller of the service scope it is sent in                                                         |
| a request sent from a service scope the code opened | no                                                                                                                                | yes                     | none, unless the scope was opened with one                                                            |
| a request sent by a singleton                       | no                                                                                                                                | yes                     | none: its mediator belongs to no scope                                                                |
| a patch, through `HandlePatch`                      | for the patch request                                                                                                             | yes, all three requests | the same caller                                                                                       |

Other code can't call a handler around the mediator: it is private, and what Keryx generates to invoke one is internal and an error to use (KRX050). Code in the handler's own class can.

### The caller belongs to a service scope

Nothing about the caller is taken from the code that happens to run around the request. `HttpContext` and anything else that flows with the call can be somebody else's: when Alice's click changes a shared object that Bob's page listens to, Bob's page runs with Alice's `HttpContext`. [Trial 5](#5-the-caller-in-a-blazor-server-session) showed it.

So a service scope has a caller only in these cases:

- it is the scope of an HTTP request: the scoped `ICallerProvider` is the one `HttpContext.RequestServices` has. Then the caller is that request's `HttpContext.User`, whoever set it, so an operation's `AuthenticationSchemes` count;
- it is the scope of a Blazor session, which a `CircuitHandler` marks;
- it is the scope SignalR opens for a call to one of the application's hubs. A hub filter marks it, and its caller is the connection's user, asked each time. SignalR runs no filter for `OnAuthenticationRefreshedAsync`, which has no caller;
- it is a scope HotChocolate opens ([GraphQL](#graphql));
- it was opened with a service identity, or with `CreateAsyncScopeWithCallerOf(services)`. The second asks the other scope each time.

A scope's caller ends with the scope, whichever way it got it. This has to be enforced: a mediator that was used once keeps working after its scope is disposed, so a loop that a component left behind would go on as its user, and Blazor's revalidation has stopped by then. LaunchPad's `ICallerProvider` and what holds a service identity or a handed-over user are disposable, and answer nobody once disposed. The check doesn't rely on it: its own scoped service ends with the scope, and from then on it asks no provider, an application's own included, and lets no delivered request run. It also gives a mediator of the application's root services no caller, which is what a singleton gets where scopes aren't validated.

Any other scope has none, and its requests are refused. A component derived from `OwningComponentBase` and a loop that a request starts are examples. That is noticed the first time the code runs, and the fix is in the line that opens the scope.

### ASP.NET Core

- **`[AllowAnonymousRequest]` doesn't open an endpoint.** The request may be sent by anyone, but a fallback policy, or `RequireAuthorization()` on a group, still holds. `AllowAnonymous = true` on the operation opens the endpoint, as today. ASP.NET Core lets one `AllowAnonymous` win over every other setting, so an attribute in a contracts library must not add one.
- **`[RequireAccessOf<TRequest>]`** is what an endpoint carries. A generated controller has no builder for each action, and a gRPC service has one for all its methods, so it is an attribute that the generators write on the action or the method, where the request has a rule. The extension `RequireAccessOf<TRequest>()` adds the same attribute as metadata. It gives ASP.NET Core one requirement, whose handler evaluates the rules of the request with the same code as the mediator's check, for the user ASP.NET Core signed in. The handler gets `IAuthorizationService` from the request's services when it runs: injecting it is a circular dependency, and every guarded endpoint would answer 500. In a project without the ASP.NET Core package the generators can't write the attribute, and the mediator alone refuses.
- **`AllowAnonymous()` around a guarded endpoint** stops the application at startup. ASP.NET Core would turn the endpoint's authorization off without a word. An `IStartupFilter` looks at all endpoints once they are mapped, and throws where the rules of a request or an event host meet `IAllowAnonymous`: on a group, a builder, a controller or a method. A request that anyone may send has nothing to turn off. A call to one that is added after the start fails, which a `MatcherPolicy` sees to. SignalR ignores `[AllowAnonymous]` for the rules on a hub's method, so those need no check.
- **`Policy`, `Roles` and `AuthenticationSchemes`** on the operation apply as well as the request's rules, at the endpoint only. They don't hold when the same request arrives another way, so a rule that must always hold goes on the request.
- **Two more ways a guard would be dropped** stop the application too: the rules on `MapFallbackToPage()`, `MapFallbackToController()` or another dynamic endpoint, which routing replaces with the page or the action, and an action under `UseMvc()`, where MVC asks `[Authorize]` and no other attribute.
- **Running a request again** (`UseExceptionHandler("/path")`, `UseStatusCodePagesWithReExecute("/path")`) runs the endpoint at that path without its authorization, as ASP.NET Core remembers that it asked for the first one. That holds for `RequireAuthorization()` too. The mediator still asks.
- **Missing middleware.** If `UseAuthorization()` doesn't run, ASP.NET Core fails the request. If `UseAuthentication()` doesn't run, nobody is signed in.

### Blazor Server

In an interactive session `HttpContext.User` is whoever opened the connection, or the user of whoever caused the current work. It is never used, because the session's scope isn't that of any HTTP request. The caller is what the session's own `AuthenticationStateProvider` says.

The answer is as current as that provider. ASP.NET Core's default one keeps the user of the connection that opened the session, or of the last one that reconnected to it. To end a session whose user was signed out or lost a role, the application registers a `RevalidatingServerAuthenticationStateProvider`, as the project template with Identity does. A reconnect puts the user of its connection back, so the application ends the cookie as well. The guide says so.

### GraphQL

Only a mutation over HTTP is resolved in the scope of the HTTP request. HotChocolate opens a scope of its own for each query resolver, for each operation over a WebSocket and for each event of a subscription. LaunchPad's package hands the caller to all three:

- A request middleware before `OperationExecutionMiddleware` tells LaunchPad's `ICallerProvider` in the scope of an operation the user HotChocolate put on the GraphQL request (its `ClaimsPrincipal` feature), which is the one who opened the connection. It does so only where HotChocolate opened the scope (the operation has its `IServiceScopeFactory` feature). An `ICallerProvider` of the application's own is asked as everywhere: null from it says that there is no caller, and one that wraps LaunchPad's gets the user from it. Only where none is registered is the scope itself given the user. The middleware keeps the operation's caller as a feature of the operation, by a type only the package has, so nothing else can put another one there.
- A scope initializer (`IServiceScopeInitializer`) gives a resolver's scope the caller of the operation, and the scope it was opened from as well: that is the scope of an event, which data loaders take their services from.
- HotChocolate initializes no scope for a field that is resolved in the scope of its operation (`[UseRequestScope]`, or `DefaultQueryDependencyInjectionScope`). For an operation that is no loss, but the scope of an event would stay without a caller. A type interceptor puts a middleware on such a field of the subscription type, which HotChocolate resolves before all others of the event.

A caller given to a scope answers only while the operation it belongs to runs. HotChocolate makes a resolver class once, with the services of the operation that needs it first, and keeps it for everybody (`ResolverProvider`), so a class with the mediator in its constructor would send everybody's requests as the user of the first subscription, for as long as that is open. The package keeps the running operation in an `AsyncLocal`: the request middleware sets it, and an execution listener at the start of each event, which HotChocolate runs outside the middleware. An operation that a resolver executes with its own services remembers the one around it. A scope that an application opened and gave a caller itself isn't bound this way.

The middleware, the listener and the interceptor belong to one schema. The joint adds them to the default one, and an application calls `UseOperationCaller()` for another. There a resolver's scope has the caller of the scope it was opened from, so HTTP works without the call, and WebSockets and events are refused.

A data loader that opens a scope of its own, as HotChocolate's generated ones do by default, has no caller: HotChocolate has no hook there.

None of them reads `IHttpContextAccessor`. A query that code runs in process, in a scope it opened, has the caller of that scope, and somebody else's `HttpContext` makes no difference. An application that replaces HotChocolate's socket interceptor and doesn't call its base has no caller there, and its guarded requests are refused.

### Received events

`Events.Consumers` sends each delivery as a `Received<TEvent>` request, which no user asked for. The broker's own access control decided who may send it. So it needs no rule, but it must not become a way in for anything else.

- `Received<TEvent>` implements the marker `IDeliveredRequest`, and `IDeliveries` says which one was delivered (`Delivered`). Both are in Foundation. `Events.Consumers` registers `IDeliveries` for the service scope of a delivery, and puts the one request it is about to send in it. Setting it is internal to that package.
- The check itself compares it with the request it is asked about, by reference, so no implementation can get that wrong. A request that is only equal, a copy made with `with`, the same request in another service scope, and one that an operation host or other code makes are all refused.
- Without the registration nothing is delivered, and the event is refused.
- An access rule or `[AllowAnonymousRequest]` on a type derived from `Received<TEvent>` is a build error, since neither is asked.
- A test of a handler can't send the request itself any more. It delivers the event without a broker through the `EventReceiver.Create(...)` and `ReceiveAsync(...)` of `Events.Consumers`, which open the scope and mark the request as a real delivery does.
- An exception that says a caller was refused, thrown out of the handler, rejects the message, in an application without the package too: the next delivery would be refused as well. Any other exception means that it is delivered again, as before.
- `EventReceiver` is as trusted as the broker. Code that calls it with what came from outside runs the handler as the service its request names.

Neither package depends on the other. The handler has no caller of its own. `[RunAsServiceIdentity]` gives the delivery's scope one, which the check does when it lets the delivered request run. Without it, whatever guarded request the handler sends is refused.

### Server-sent events and SignalR

An event host is an endpoint, and takes the same attributes as a request, checked when a client connects. There is no mediator behind it, so the endpoint is all that guards it:

- **Its rules are added to what it has today.** A host that sets none of `Policy`, `Roles`, `AuthenticationSchemes` and `AllowAnonymous` calls `RequireAuthorization()`, and goes on calling it when it has a rule. Without that call `[RequireSignedIn]` would replace an application's stricter default policy with a weaker rule.
- With the package, a host over one of these two states a rule, or sets one of those four on `[EventHost]`. One that says nothing is closed to anonymous clients, as today. It is an error (LPAD6012) so that nobody forgets a scope, for the project's own hosts only, since an application can't change a library's.
- **A host with a rule needs the ASP.NET Core package in its own project**, also in a library. Without it the endpoint can't ask the rule. That is an error (LPAD6010), and the host gets no `Map{Host}()`, so turning the error off opens nothing. Where another generator writes the rule, which LaunchPad's doesn't see, `Map{Host}()` is there and throws.
- A rule together with `AllowAnonymous = true` is an error (LPAD4010, which today knows only the settings of `[EventHost]`). `[AllowAnonymousRequest]` on a host is LPAD4011, as `AllowAnonymous` already says it and nothing reads the attribute, and the host isn't generated.
- An `AllowAnonymous()` around the host stops the application at startup, as for an operation. As there is no mediator to refuse later, the host's own endpoint says so too, and doesn't rely on the joint.
- The rules decide who may connect, not which events a client gets. A connection isn't checked again while it lasts, but it ends when the caller's token or sign-in expires, unless the application turns that off.
- The scopes are published in the AsyncAPI document. AsyncAPI has them on the security scheme itself, and only on one of OAuth 2.0 or OpenID Connect, so an operation has a copy of the scheme for each alternative, and another scheme gets them as `x-scopes`. A Service Bus host takes no rules.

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

- **At the endpoint** the body is the same as the union case's, so a client can't tell which of the two refused it. The authentication scheme answers first. Where it leaves a 401 or 403 without a body, LaunchPad writes the body, and `WWW-Authenticate` names the scopes (`Bearer scope="rockets:write"`, with `error="insufficient_scope"` on a 403, as RFC 6750 says; a trailer over gRPC). A scheme that redirects to a sign-in page still does so for a page. Generated Minimal API endpoints call ASP.NET Core's `DisableCookieRedirect()`, for which cookie sign-in answers with a status instead. Generated controllers have that from `[ApiController]`. An application's `IAllowCookieRedirectMetadata` on a group brings the redirect back.
- **`WWW-Authenticate`** gets the scopes in the challenge of the `Bearer` scheme, or is written where no scheme left a challenge. Another scheme's stays as it is. A signed-in caller who fails a named policy gets none, since no scope would help. Of `[RequireAnyScope]` it names the first scope.
- **Over gRPC** the answer is always a status, also where the scheme redirects: a gRPC client can't follow it.
- **A controller's body** differs from a Minimal API's by the `type` and the `traceId`, as the union cases of the generated servers do, and the endpoint follows either.
- **A refusal in the mediator only**, behind an endpoint written by hand, has no `WWW-Authenticate`.
- An application that registers its own `IAuthorizationMiddlewareResultHandler` keeps it.

## What else in the pipeline changes

**Validation.** It runs after the check. A refused caller sees no validation error, and at the endpoint no 400, 422 or 428.

**Idempotency** ([ADR-0016](../adr/0016-idempotency-is-a-mediator-behavior.md)):

- The check runs first, so a stored answer is only replayed to a caller who may still send the request. A refusal by the check is never stored.
- The package replaces LaunchPad's own `IIdempotencyScope`, and leaves an application's alone, with one that names the caller the check used: the issuer, the user's ID and the client ID, each escaped before they are joined. The ID is the name identifier or `sub` claim, the issuer is that claim's `Issuer`, with the authentication type beside it where the claim was made without one, and the client is `client_id`, `azp` or `appid`. A caller with several authenticated identities, such as a cookie and a token, is named by all of them. A service identity is named by its own name, in a form no user can have. LaunchPad's own scope is registered after every joint that doesn't say when it runs, and only where there is none yet.
- The check hands the caller on with the call, in an `AsyncLocal` it sets around the rest of the pipeline, for every request it lets run: open and delivered ones too, as "nobody" when nobody is signed in, and as unknown when nothing says who it is. Otherwise two signed-in users who send an open request with the same key would share an answer, and a request sent from another's handler would be stored for that other caller. A field in the service scope would be shared by requests that run at the same time.
- The idempotency scope answers with no caller for "nobody" and with an unknown one, whose key is refused, where nothing says who it is: a scope that a user's request opened without its caller has a user behind it. `ICallerProvider` tells the two apart with null and a principal without an authenticated identity, which every rule refuses alike. It throws where the check set nothing, since it didn't run.
- A stream has no idempotency key, so the check sets nothing for it. A request that a stream's handler sends is checked itself.
- An application with tenants that the issuer doesn't tell apart registers a scope of its own that names the tenant. Otherwise the same user and key get one tenant's answer in another.
- For a signed-in caller with an authenticated identity that has no ID the request fails, also where another of its identities has one, such as a gateway's. Two such callers would otherwise get each other's answers. A client ID alone is not enough, as it can't be told from a user's token without an ID, whose users would share the key. An issuer that gives a client's own token no `sub` needs a claims transformation that adds one to that identity, with the token's issuer as the claim's, or a scope of the application's own. A claim made without an issuer has the same one for every token. This holds for every request with a key, `[AllowAnonymousRequest]` ones included, since the scope doesn't know the request.
- A handler's own `Unauthorized` or `Forbidden` answer, or any other case that answers 401 or 403, is not stored, so a caller who is given the right can send the request again with the same key. One that was stored before the change isn't replayed. This changes Foundation, and so every application that uses idempotency keys.
- A replayed answer skips the handler, and with it the rules in the handler.

**Conditional GETs.** The handler runs before a 304 is answered, and the check before the handler, so a refused caller gets 401 or 403 and never a 304. The response of a GET whose request has an access rule carries `Cache-Control: private` unless something set the header. It is set when the response starts, so it is on an error case and a stream too. With an `[ETag]` member it is `private, no-cache`, as today.

**Streams.** The check runs when the first item is asked for, not when `Stream` is called. A stream isn't checked again while it runs.

**Notifications** are handled inside the process and have no caller of their own. An access rule on one is a build error. A handler of a notification that sends a request is checked like any other sender.

## The service identity

- It belongs to the service scope that was opened with it, for as long as that lasts. Code can't give one to a scope that exists already. So it can't replace a user, and it can't end up on the application's root provider, where every singleton that sends a request would run as it.
- `[RunAsServiceIdentity]` is the one exception. The check gives the identity to the delivery's scope, which `Events.Consumers` opened before and which has no caller, through something internal.
- It isn't passed on. A scope opened within one that has a service identity has none.
- Code that has to do more than its user may opens a scope with an identity, which is easy to find in a review.
- It is a `ClaimsPrincipal` like any other, with a `scope` claim, so policies apply to it. In the log its ID is `service:launch-watcher`. It has the claim also when it has no scope, so a role among its other claims stands for none.
- It comes before `ICallerProvider`, also an application's own.
- The provider that is there without the ASP.NET Core package answers with it and with nobody else, so a service that asks for the caller sees it in a worker too. An application's own provider isn't told.
- LaunchPad doesn't verify the name. It is the application's own code speaking for itself.

**A host LaunchPad doesn't know**, such as Azure Functions or Blazor WebAssembly, has no `ICallerProvider` that knows a user, so every request with a rule is refused. A function that a user calls over HTTP needs a provider that reads the user. A service identity there would give every caller the rights of the service, anonymous ones too. Only timers and queues name one. In the browser a check protects nothing, since the user controls the code.

## What is published

The rules are combined into alternatives. Each `[RequireScope]` adds its scopes to all of them, and each `[RequireAnyScope]` multiplies them. An alternative that contains another is dropped.

| Document | How                                                                                                                                                                                                                               |
| -------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| OpenAPI  | a security requirement for each alternative, in the application's own security scheme. If it declares none, LaunchPad declares a bearer token: a requirement of a scheme the document doesn't declare would read as "no security" |
| GraphQL  | HotChocolate's own `@requiresScopes`, whose argument is the alternatives, and `@authenticated`. They describe, and the mediator enforces                                                                                          |
| AsyncAPI | a security requirement on the operations of the event host                                                                                                                                                                        |
| gRPC     | nothing. There is no standard for scopes on a method                                                                                                                                                                              |

`[RequireSignedIn]` and a named policy publish only that the caller must be signed in. An `[AllowAnonymousRequest]` operation publishes no requirement. In GraphQL, a request whose rules name scopes has `@requiresScopes` alone, since nobody has a scope without signing in, and any other request with a rule has `@authenticated`. A `[RequireAnyScope]` with a name the generator can't read is left out: a gateway that goes by the schema would refuse a caller who has that scope. A `[RequireScope]` with such a name shows the others, which asks for less than the mediator does. `ScopeAlternatives` (`foundation/src/Analyzers/Authorization`) does the combining for every document. An operation's own `Policy` and `Roles` publish 401 and 403, as today.

The generated transformer of an operation leaves its alternatives on the operation, and `SecurityRequirementFilter` in the OpenAPI package writes the requirements once the document is complete, because an application usually declares its scheme in a document transformer. Of several schemes those with scopes of their own are used (OAuth 2.0 and OpenID Connect), and else all of them. An application that has ASP.NET Core's OpenAPI package without LaunchPad's gets no requirements. Where an operation names its `AuthenticationSchemes` and the document declares schemes of the same names, those are used, as its endpoint takes no other. Where the application asks for a scheme in the whole document, an operation with `AllowAnonymous = true` says `security: []`. One whose request has `[AllowAnonymousRequest]` alone doesn't: its endpoint may still ask for a sign-in, with a fallback policy for example. A hand-written endpoint with `RequireAccessOf` publishes nothing: LaunchPad doesn't describe who may call a hand-written endpoint today either.

## Diagnostics

The block LPAD6xxx is authorization's. All are errors unless they say otherwise.

| ID       | When                                                                                                                                                                                                                            | Code fix                                                                 |
| -------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------ |
| LPAD6001 | a request has no access rule: one of the project, or in a host, one of a referenced library                                                                                                                                     | writes `[RequireScope("")]`, which is LPAD6003 until someone fills it in |
| LPAD6002 | the response of a request with a rule can carry neither `Unauthorized` and `Forbidden` nor `Problem`                                                                                                                            | adds the cases                                                           |
| LPAD6003 | a name that can't exist: a blank scope, policy or service, none at all, or a scope with white space                                                                                                                             |                                                                          |
| LPAD6004 | an access rule, `[AllowAnonymousRequest]` or `[RunAsServiceIdentity]` where nothing asks it: on a notification, a received event, a Service Bus host, the class around a request, or any other type                             | moves it to the request, where the class has one                         |
| LPAD6005 | a patch request doesn't have every rule of its full request, so a refused caller could learn whether the thing exists                                                                                                           | adds the missing rules                                                   |
| LPAD6006 | the application excludes the check (`[assembly: ExcludeBehavior(typeof(AuthorizationCheck))]`)                                                                                                                                  | removes the exclusion                                                    |
| LPAD6007 | warning: a behavior is ordered before the check, so it could answer without it                                                                                                                                                  |                                                                          |
| LPAD6008 | a host has a request with access rules and doesn't have the package, so nothing would ask them                                                                                                                                  |                                                                          |
| LPAD6009 | `[AllowAnonymousRequest]` together with a rule, on the request or its base classes                                                                                                                                              |                                                                          |
| LPAD6010 | a server-sent event or SignalR host has an access rule and its project doesn't reference the ASP.NET Core package                                                                                                               |                                                                          |
| LPAD6011 | warning: a web application has the authorization package and not the one for ASP.NET Core                                                                                                                                       |                                                                          |
| LPAD6012 | with the package, a server-sent event or SignalR host of the project states nothing about who may connect                                                                                                                       |                                                                          |
| LPAD6013 | warning: the rules make more than 16 alternatives. The first 16 are published, and each of them is enough                                                                                                                       |                                                                          |
| LPAD6014 | an attribute that implements `IAuthorizeData`, `IAuthorizationRequirementData` or `IAllowAnonymous` and isn't LaunchPad's: on a request or its base classes, the class around it, its handler, or a notification or its handler |                                                                          |

- **No code fix decides who may send a request.** LPAD6001's leaves an error to fill in. No fix of this block has a "fix all", so `dotnet format`, which this repository runs in a commit hook and in CI, never applies them.
- **Generated code is analyzed too.** A request declared in a `.razor` file must not be passed over.
- **A missing rule is reported beside nothing else.** A request with a foreign attribute, or with an attribute on the class around it, gets LPAD6014 or LPAD6004 and not LPAD6001 as well.
- **A patch request** is one that tracks the members of another request (`IPropertyTracking<TRequest>`), whether or not its handler has the generated `HandlePatch`. `[RequireSignedIn]` is met by any other rule, so LPAD6005 doesn't ask for it beside one.
- **A notification has no caller to ask about**, so a foreign attribute on one, or on its handler, is LPAD6014 as well. One on the class around them is not: that can be a page or a controller, whose attributes ASP.NET Core reads.
- **On hosts the older diagnostics stay**, so that one mistake is one report and is found without the package too. LPAD1058 reports an authorization attribute on an operation host, LaunchPad's rules included. LPAD4011 reports a foreign one on an event host, a rule of LaunchPad's on one over Service Bus, and `[AllowAnonymousRequest]`. There LPAD6014 reports nothing, and LPAD6004 only `[AllowAnonymousRequest]` on an operation host. LPAD6012 is silent beside LPAD4011. `EventHostReader.IgnoredAttributes` is the one list that both the generator and this analyzer read.
- **What the source alone shows is reported while someone types**, one type at a time. What needs every referenced assembly (the requests and behaviors of libraries, LPAD6008) is reported at the end of a build, by a descriptor of its own with the same ID, because an ID that is reported both ways can't be one descriptor.
- `AllowAnonymous = true` on an operation whose request has a rule is LPAD1060, in the API generators' block, on every transport and whether or not the server has the ASP.NET Core package. So is `[AllowAnonymous]` on the class of a controller or gRPC service.
- **Requests of a library** are found by looking at every type of the referenced assemblies that reference Keryx. These diagnostics have no place in the source, so they can be turned off only for the whole project. Only a host reports them, and a behavior that its `[assembly: ExcludeBehavior]` takes out is left out. For a library that was built without the analyzer, the host reports what would let a request run: a behavior in front of the check (LPAD6007), and a rule or a foreign attribute on a handler, its base classes or the classes around it (LPAD6004, LPAD6014). The library's other mistakes only make the check refuse, and stay with the library's own build.
- **A rule on an abstract class** may be meant for requests in another project, so it is no mistake by itself. It is reported once a handler derives from the class or is declared in it (LPAD6004). Any other class derived from it is left alone, since the requests may be elsewhere. A request whose error is turned off is refused when it is sent.
- **LPAD6008 is found without the package**: the attribute's name and assembly can be read although its type can't be loaded. It is the one message an application without the package can get, and only for a library that does use it. The rule may be on a base class in another library than the request, which then references nothing of the package, so every library with requests is read once any reference of the host has the package.
- **A library that references the package with `PrivateAssets`** (`all`, `compile` or `runtime`) hides it from its hosts. The package's build files make that an error in the library's own build (LPADAUTH0001), not a diagnostic that can be turned off. They see the library's own references. What a library in between hides is LPAD6008's.
- **A host that doesn't run LaunchPad's analyzer** gets no build errors. If it has the package, a request with no rule is still refused. If it has neither, nothing notices.
- A test project is a Keryx host too, so its own requests state a rule.

## What can go missing, and what happens then

| What is missing or wrong                                                               | At build                              | At run time                                                                                                    |
| -------------------------------------------------------------------------------------- | ------------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| the rule of a request                                                                  | LPAD6001                              | refused, logged as an error                                                                                    |
| a policy                                                                               |                                       | refused, logged as an error                                                                                    |
| the handler of a policy's requirement                                                  |                                       | refused, logged as a rule the caller doesn't meet: ASP.NET Core can't tell the two apart                       |
| the package's services, in an application that doesn't apply joints                    |                                       | every request fails, and an anonymous group around an event host with a rule fails the application's endpoints |
| the way to answer a refusal                                                            | LPAD6002                              | refused with an exception instead of a case                                                                    |
| the check, excluded                                                                    | LPAD6006                              | the application doesn't start                                                                                  |
| the rule, which is on a class around the request                                       | LPAD6004, LPAD6014                    | refused, logged as an error                                                                                    |
| the rule, which is on a separate handler class, or a foreign attribute on an interface | LPAD6004, LPAD6014 for the class      | **the request runs**, if the request itself is open or its rule passes                                         |
| the check, in an application that never starts a host                                  | LPAD6006                              | **the request runs**                                                                                           |
| a behavior in front of the check that answers itself                                   | LPAD6007                              | **the request is answered**                                                                                    |
| the package, in a host with guarded requests                                           | LPAD6008, and an error in the library | **the request runs**                                                                                           |
| the ASP.NET Core or HotChocolate package                                               | LPAD6011 where neither is there       | nobody is signed in, or no query is, and requests with a rule are refused                                      |
| the ASP.NET Core package, in a project with a guarded event host                       | LPAD6010                              | the host has no endpoint to map                                                                                |
| the caller of a request, a session or a scope                                          |                                       | refused                                                                                                        |
| the registration that says an event was delivered                                      |                                       | the event is refused and its message rejected                                                                  |
| a delivery's scope without a caller: it has one already                                |                                       | the event is refused and its message rejected, logged as an error                                              |
| an operation's authorization at the endpoint                                           |                                       | the mediator refuses                                                                                           |
| an event host's rule, turned off by an `AllowAnonymous()` around it                    | LPAD4010 on the host itself           | the application doesn't start                                                                                  |

The four in bold are the ones only the build can see. Turning those diagnostics off is a decision to do without the check. A build with `RunAnalyzers=false` or `RunAnalyzersDuringBuild=false` reports none of them, so at least one build of each host in CI runs the analyzers. The guide says so.

## What stays with the application

- **Rules about the data.** "Only the owner may edit" needs the data, so the handler checks it and answers `Forbidden`, or `NotFound` where the caller shouldn't learn that it exists.
- **List filters.** A handler that lists what a caller may see filters it. A forgotten filter gives no error.
- **Code that reads the database without a request**, such as a hand-written GraphQL query or a page with a `DbContext`.
- **Endpoints without a request**, such as health checks, static files and hand-written ones. The guide recommends ASP.NET Core's fallback policy for them.
- **A replayed idempotent answer**, which skips the handler's own rules for as long as the entry lives, 24 hours by default.
- **A behavior it orders before the check** on purpose.
- **Long connections.** A stream, a connection to one of the application's own hubs, and GraphQL over a WebSocket keep the user they began with. Those of an event host end when the token or sign-in expires, and a role or scope taken away before that counts until then.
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

Neither ADR was changed before its ticket, since both describe what LaunchPad does.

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

- **An endpoint with a requirement in its metadata** answered 401 and 403 to a request with an unreadable body, and 400 only to a caller who was allowed. `AllowAnonymous()` on it turned that off, also inside a group with `RequireAuthorization()`, and without a word.
- **`[RequireAccessOf<TRequest>]`** on a controller action, on one method of a code-first gRPC service and on a Minimal API endpoint answered 401, 403 and 200, and left the action and the method beside it open. A startup filter that reads all endpoints stopped the application for each of them, and for a hub, in an anonymous group, and for `AllowAnonymous()` on the gRPC builder and on a branch with its own `UseEndpoints`. A handler that injected `IAuthorizationService` made every endpoint answer 500; one that asked for it when it ran evaluated a named policy.
- **A default policy that wants a tenant** wasn't asked for an endpoint that had only a rule, and was once `RequireAuthorization()` was there too. A fallback policy was asked with a rule alone.
- **Cookie sign-in** redirected for a plain endpoint, and answered 401 for one with `DisableCookieRedirect()` and for an `[ApiController]`.
- **HotChocolate's scopes.** With the middleware and the initializer above, a query, a mutation, a subscribe resolver and three events in a row over a WebSocket had the connection's user, although another user's request raised the events. A query run in process in Bob's scope had Bob while `HttpContext` said Alice, and one in a scope of nobody had nobody.
- **A disposed scope.** With Keryx, a mediator used before its scope was disposed ran the check again afterwards. With a disposable caller it refused, also for a scope that had the caller of a disposed one. A mediator that had not been used threw.
- **The caller handed on with the call.** Two users with one key on an open request got their own answers, a nested open request in a scope of nobody was stored for nobody, and the outer handler still had its caller afterwards.
- **ASP.NET Core's JWT handler** gave `scp` its long name, and put the token's issuer on every claim. It made no claim of an empty array.
- **A blank policy name** let any signed-in user in.
- **HotChocolate 16.8.3** has `@requiresScopes` and `@authenticated` with the alternatives this design publishes (read from its documentation, not run).

## The security reviews

Two rounds attacked this design on 2026-12-28, by reviewers who had not seen the reasons behind it.

The first found, among others, a session that ran as another user, a service identity on the root provider, event hosts opened by a group, code fixes that would have chosen a rule by themselves, blank policy names, an inherited `[AllowAnonymousRequest]`, and a self test that covered one kind of request of three.

The second found rules that couldn't be put on a controller action or a gRPC method, an idempotency key that two users shared for an open request, GraphQL over a WebSocket without a caller, a caller that outlived its scope, an application's own authorization attributes ignored without a word, and event hosts that lost the default policy. It also led to leaving out a way for an application to state the rules of a library's request. No library needs it so far, an application couldn't have put the refusals in the library's response, and it can be added later without a change to the rest.

A third attacked what [#3578](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3578) built, on running applications, on 2026-12-29. It found no way to act as another user. It found three ways to lose the guard of an endpoint without a word: `UseMvc()`, a dynamic fallback, and an endpoint mapped after the start. All three are errors now. A very long chain of `CreateAsyncScopeWithCallerOf` (tens of thousands of scopes, each opened from the one before) overflows the stack, which is left as it is.

What can't be closed is under [what can go missing](#what-can-go-missing-and-what-happens-then) and [what stays with the application](#what-stays-with-the-application).
