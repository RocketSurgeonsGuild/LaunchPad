---
title: Authorization diagnostics
description: What LPAD6001 to LPAD6014 mean, which are about the access rules of requests and event hosts.
---

These are about the access rules of requests and event hosts, in a project that references `Rocket.Surgery.LaunchPad.Authorization`. LPAD6008 is for one that
doesn't. [What the build reports](../../concepts/authorization/#what-the-build-reports) says when an application is told about the requests of its libraries, and what no
code fix decides for you.

Don't turn these off. Most of the mistakes only make LaunchPad refuse the request, but some **let it run**: a package the application doesn't
have (LPAD6008), a behavior that answers before the check (LPAD6007), and a rule on a separate handler class (LPAD6004, LPAD6014).

## LPAD6001

**Error.** A request says nothing about who may send it, so everyone is refused.

**To fix it:** add `[RequireScope]`, `[RequireAnyScope]`, `[RequirePolicy]` or `[RequireSignedIn]`, or `[AllowAnonymousRequest]` if anyone may send it. The code fix writes `[RequireScope("")]` for you to fill in.

## LPAD6002

**Error.** A request has a rule, and its response can't say that the caller was refused, as it has no case for it or only one of the two.

**To fix it:** make the response a union with `Unauthorized` and `Forbidden` cases, or with a `Problem` case. The code fix adds them to a union of your own.

## LPAD6003

**Error.** A rule names a scope or a policy that can't exist: none, a blank one, or a scope with white space in it. Or a `[RunAsServiceIdentity]` names no service.

**To fix it:** write each scope as an argument of its own, and give a policy or a service its name.

## LPAD6004

**Error.** An access rule or a `[RunAsServiceIdentity]` is where nothing asks it, such as a rule on a notification, a received event, a handler or the class around a request.

**To fix it:** put it on the request. The code fix moves it where the class has one. Remove it from a received event, which comes from no user. `[RunAsServiceIdentity]` belongs on a type derived from `Received<TEvent>`, and on each of them, as it is not inherited.

## LPAD6005

**Error.** A request that patches another one lacks a rule of that one, so a caller who will be refused could learn whether the thing exists.

**To fix it:** add the missing rules. The code fix does.

## LPAD6006

**Error.** `[assembly: ExcludeBehavior(typeof(AuthorizationCheck))]` takes the check out of the application, so nothing asks the rules.

**To fix it:** remove it. The code fix does.

## LPAD6007

**Warning.** A behavior can run before the check, so it sees requests that will be refused, and could answer them.

**To fix it:** give it the phase `Outermost` or a later one, and an order above `int.MinValue`.

## LPAD6008

**Error.** A library states who may send its requests, and the application can't see the package that asks, so everyone may send them.

**To fix it:** add a `PackageReference` to `Rocket.Surgery.LaunchPad.Authorization` to the application.

## LPAD6009

**Error.** A request says `[AllowAnonymousRequest]` and has an access rule, itself or from a base class. The rule is asked and the other is ignored.

**To fix it:** keep the one that is meant.

## LPAD6010

**Error.** An event host has an access rule, and its project doesn't have the package whose endpoint asks it. The host gets no `Map{Host}()`, so nobody can connect to it.

**To fix it:** add a `PackageReference` to `Rocket.Surgery.LaunchPad.Authorization.AspNetCore` to the project of the host, a library too.

## LPAD6011

**Warning.** A web application has `Rocket.Surgery.LaunchPad.Authorization` and not `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`, and neither it nor a library has an `ICallerProvider`. So no user is signed in, and a request with an access rule is refused unless a service sends it. The LaunchPad SDK adds the package only where the application references `Rocket.Surgery.LaunchPad.Authorization` itself.

**To fix it:** add a `PackageReference` to `Rocket.Surgery.LaunchPad.Authorization.AspNetCore` to the application.

## LPAD6012

**Error.** An event host over server-sent events or SignalR says nothing about who may connect, so every signed-in client that the default policy lets in may.

**To fix it:** add an access rule, such as `[RequireScope]`, or `[RequireSignedIn]` if a sign-in is enough. Or set `Policy`, `Roles`, `AuthenticationSchemes` or `AllowAnonymous = true` in its `[EventHost]`. See [who receives an event](../../concepts/events/#who-receives-an-event).

## LPAD6013

**Warning.** The rules of a request or an event host make more than 16 sets of scopes, each of which is enough. Each `[RequireAnyScope]` multiplies them. The OpenAPI and AsyncAPI documents and the GraphQL schema list the first 16, so a client that has only another set doesn't learn that it may call. All of the rules are checked.

**To fix it:** join the `[RequireAnyScope]` rules, or use fewer scopes. See [what the OpenAPI documents say](../../concepts/authorization/#what-the-openapi-documents-say).

## LPAD6014

**Error.** An authorization attribute that isn't LaunchPad's, such as `[Authorize]`, is on a request, a class it derives from, the class around it, a notification or a handler, where nothing checks it.

**To fix it:** put what it asks for in a policy and name that with `[RequirePolicy]` on the request.
