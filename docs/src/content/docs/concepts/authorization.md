---
title: Authorization
description: A request states who may send it, and LaunchPad checks that in the mediator, before validation and before a stored answer is replayed, however the request arrives.
---

With `Rocket.Surgery.LaunchPad.Authorization` a [Keryx](https://github.com/RocketSurgeonsGuild/Keryx) request carries its own **access
rules**. LaunchPad checks them in the mediator, so they hold however the request arrives: over HTTP, gRPC or GraphQL, from a worker, or
from another handler. A request that states nothing is a build error, and is refused if it is sent anyway.

:::caution[In progress]
The package is being built ([#3324](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3324)). This page describes what works: the rules
and the check in the mediator. These parts are not there yet:

- the caller of an ASP.NET Core application, and rules at the endpoint;
- the caller of a GraphQL field;
- service identities for background work;
- a caller's own stored answers: until then [idempotency keys](../../guides/api-generators/) belong to an operation and not to a caller, unless
  the application registers an `IIdempotencyScope`, so a caller who may send a request can get the answer another one got for the same key;
- received events, which an application with this package **refuses** for now.

Until then an application writes its `ICallerProvider` itself, as below. The [settings of an
operation](../../guides/api-generators/#authorization) work without this package.
:::

The package is opt-in, and the SDK doesn't add it. Reference it in the projects that declare requests:

```xml
<PackageReference Include="Rocket.Surgery.LaunchPad.Authorization" Version="1.0.0" />
```

It uses ASP.NET Core's policies, requirements and handlers without the ASP.NET Core shared framework, so a worker or a console application can use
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

An `ICallerProvider` says who the caller of its service scope is. Register it as a scoped service:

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
- Without a provider there is no caller, and only requests with `[AllowAnonymousRequest]` run.
- It answers for its own scope. Don't take the caller from `IHttpContextAccessor` or anything else that flows with the call: that can be
  another user's.
- A caller ends with the service scope. A mediator that is used after its scope was disposed has none, and neither has a mediator a
  singleton holds, which belongs to no scope.
- A request can't be sent while `ExecutionContext.SuppressFlow()` is in effect. It fails, since its caller could be mixed up with another's.
- A handler that opens a service scope of its own has no caller in it. The requests it sends there are refused, unless they are open.

:::caution[A service's constructor can't depend on the caller]
Keryx creates what the handler and the behaviors of a request inject **before** the check runs. A service whose constructor throws without a
user makes a request fail with that exception, for a caller who should have got an `Unauthorized`. One that keeps the user in its constructor
may keep nobody. Ask for the caller in the method that needs it.
:::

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
[idempotency key](../../guides/api-generators/). Your own behaviors don't see a refused request either.

The answer doesn't say which rule failed. The log does, with the request, the rule and the caller's ID. It is written at information level, or at
error level where the application made a mistake: a request without a rule, a policy that doesn't exist, or an attribute nobody checks.

The counter `launchpad.authorization.refusals` has the request, the rule and the reason, and never the caller. Add the meter to
OpenTelemetry:

```csharp
services.AddOpenTelemetry().WithMetrics(metrics => metrics.AddMeter(AuthorizationInstrumentation.Name));
```

| Reason                | What it means                                                                        |
| --------------------- | ------------------------------------------------------------------------------------ |
| `not_signed_in`       | there is no caller, or one who isn't signed in                                       |
| `rule_not_met`        | the caller doesn't meet the rule. A requirement that no handler knows ends here too  |
| `no_rule`             | the request states no rule                                                           |
| `foreign_attribute`   | the request has an authorization attribute that isn't LaunchPad's                    |
| `misplaced_rule`      | a class around the request has an authorization attribute                            |
| `policy_not_found`    | there is no policy of that name                                                      |
| `policy_with_schemes` | the policy names authentication schemes                                              |
| `no_requirement`      | the policy asks for nothing                                                          |
| `not_delivered`       | the request is one that only LaunchPad delivers (`IDeliveredRequest`), and it didn't |

## What the build reports

LaunchPad's analyzer reports a request nobody guards, and rules that nobody asks, in every project that references the package. All of these are
errors, apart from the warning LPAD6007:

| ID       | What is wrong                                                                                                                                               | Code fix                                         |
| -------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------ |
| LPAD6001 | A request has no access rule. An application is also told about the requests of the libraries it references                                                 | writes `[RequireScope("")]`, for you to fill in  |
| LPAD6002 | The response of a request with a rule can carry neither `Unauthorized` and `Forbidden` nor `Problem`                                                        | adds the missing cases to a union of your own    |
| LPAD6003 | A scope or policy name that can't exist: none at all, a blank one, or a scope with white space                                                              |                                                  |
| LPAD6004 | An access rule where the mediator doesn't ask it, such as on a notification, a handler or the class around the request                                      | moves it to the request, where the class has one |
| LPAD6005 | A request that patches another one lacks a rule of that request, so a refused caller could learn whether the thing exists                                   | adds the missing rules                           |
| LPAD6006 | `[assembly: ExcludeBehavior(typeof(AuthorizationCheck))]` takes the check out                                                                               | removes it                                       |
| LPAD6007 | Warning: a behavior runs before the check, so it sees requests that will be refused and could answer them                                                   |                                                  |
| LPAD6008 | An application doesn't have the package, and a library it references has requests with access rules                                                         |                                                  |
| LPAD6009 | `[AllowAnonymousRequest]` beside a rule                                                                                                                     |                                                  |
| LPAD6014 | An authorization attribute that isn't LaunchPad's on a request, a base class of it, the class around it or its handler, or on a notification or its handler |                                                  |

- **No code fix decides who may send a request.** The one for a missing rule leaves an error behind until you name the scope. None can be applied
  to a whole project at once, and `dotnet format` applies none of them.
- **An application without the package sees none of them**, except LPAD6008.
- An application is also told what its libraries leave open: LPAD6001, and LPAD6004, LPAD6007 and LPAD6014 where a library's request would run in spite of an attribute that
  looks like a rule. A build reports these, and not the editor while you type.
- On an [operation host](../../guides/api-generators/#authorization) LPAD1058 reports authorization attributes that do nothing, and on an [event host](../events/) LPAD4011 does.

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

- **Rules about the data.** "Only the owner may edit" needs the data, so the handler checks it and answers `Forbidden` or `NotFound`.
- **Lists.** A handler that lists what a caller may see filters it.
- **Code without a request**, such as an endpoint that reads the database itself.
- **A stream that is running.** The caller is checked when its first item is asked for.
