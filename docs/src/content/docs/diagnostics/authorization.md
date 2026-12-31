---
title: Authorization diagnostics
description: What LPAD6001 to LPAD6014 mean, which are about the access rules of requests.
---

These are about the access rules of requests, in a project that references `Rocket.Surgery.LaunchPad.Authorization`. LPAD6008 is for one that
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

**Error.** A rule names a scope or a policy that can't exist: none, a blank one, or a scope with white space in it.

**To fix it:** write each scope as an argument of its own, and give a policy its name.

## LPAD6004

**Error.** An access rule is where the mediator never asks it, such as on a notification, a handler or the class around a request.

**To fix it:** put it on the request. The code fix moves it where the class has one. Remove it from a received event, which comes from no user.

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

## LPAD6013

**Warning.** The rules of a request make more than 16 sets of scopes, each of which is enough to send it. Each `[RequireAnyScope]` multiplies them. The OpenAPI document and the GraphQL schema list the first 16, so a client that has only another set doesn't learn that it may call. The mediator checks all of the rules.

**To fix it:** join the `[RequireAnyScope]` rules, or use fewer scopes. See [what the OpenAPI documents say](../../concepts/authorization/#what-the-openapi-documents-say).

## LPAD6014

**Error.** An authorization attribute that isn't LaunchPad's, such as `[Authorize]`, is on a request, a class it derives from, the class around it, a notification or a handler, where nothing checks it.

**To fix it:** put what it asks for in a policy and name that with `[RequirePolicy]` on the request.
