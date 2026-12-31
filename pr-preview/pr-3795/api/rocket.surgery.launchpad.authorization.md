# Rocket.Surgery.LaunchPad.Authorization

- Package: `Rocket.Surgery.LaunchPad.Authorization`
- Version: `2.0.1-pr.1771`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/foundation/src/Authorization)
- NuGet: [Rocket.Surgery.LaunchPad.Authorization](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Authorization)

## Namespaces

### Rocket.Surgery.LaunchPad.Authorization

- [AccessGuard](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/accessguard.md) -- `class` `sealed` -- Decides whether a request may run in one service scope. [AuthorizationCheck](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) can't run without it, so an application that doesn't apply the package's joint can't send a request.
- [AccessRuleAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/accessruleattribute.md) -- `class` `abstract` -- States who may send a request. It is the base of [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md), [RequireAnyScopeAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md), [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md) and [RequireSignedInAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/requiresignedinattribute.md).
- [AccessRuleOptions](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/accessruleoptions.md) -- `class` `sealed` -- How access rules are checked.
- [AllowAnonymousRequestAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/allowanonymousrequestattribute.md) -- `class` `sealed` -- Anyone may send the request, signed in or not.
- [AuthorizationCheck](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) -- `class` `static` -- Refuses a request whose access rules its caller doesn't meet, in every pipeline of every application that has this package, before any other behavior runs ( `docs/adr/0022-a-request-states-who-may-send-it.md`).
- [AuthorizationInstrumentation](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/authorizationinstrumentation.md) -- `class` `static` -- The metrics of access rules. The counter `launchpad.authorization.refusals` counts the refused requests by request, rule and reason. It doesn't say who was refused, which would make a time series for each caller; the log does. A refusal is also an event on the current span.
- [AuthorizationProbes](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/authorizationprobes.md) -- `class` `static` -- The requests the package sends itself when the host starts, to see that [AuthorizationCheck](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) is in the application's pipelines. Only the check answers them; a handler that runs says so. Keryx composes requests with a response, without one and streams separately, so there is one of each.
- [CallerServiceScopeExtensions](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/callerservicescopeextensions.md) -- `class` `static` -- Opens a service scope with the caller of another one.
- [IAuthorizationRefusal<TResponse>](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/iauthorizationrefusal-1.md) -- `interface` -- Makes the response that refuses a request: its `Foundation.Unauthorized` or its `Foundation.Forbidden` case. Without one registered for a response, a refusal throws `Foundation.NotAuthenticatedException` or `Foundation.NotAuthorizedException`.
- [ICallerProvider](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/icallerprovider.md) -- `interface` -- Says who the caller of its service scope is. LaunchPad asks it for every request that is sent in the scope, open ones too, and remembers nothing, so a caller that changes within the scope is seen.
- [Request](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/rocket.surgery.launchpad.authorization.authorizationprobes.streamed.request.md) -- `struct` `readonly` -- The request.
- [Request](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/rocket.surgery.launchpad.authorization.authorizationprobes.withoutresponse.request.md) -- `struct` `readonly` -- The request.
- [Request](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/rocket.surgery.launchpad.authorization.authorizationprobes.withresponse.request.md) -- `struct` `readonly` -- The request.
- [RequireAnyScopeAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md) -- `class` `sealed` -- Only a caller with at least one of the scopes it names may send the request.
- [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md) -- `class` `sealed` -- Only a caller who passes the ASP.NET Core policy of this name may send the request.
- [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md) -- `class` `sealed` -- Only a caller with every scope it names may send the request.
- [RequireSignedInAttribute](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/requiresignedinattribute.md) -- `class` `sealed` -- Any caller who is signed in may send the request, a service identity too.
- [RoleScopes](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/rolescopes.md) -- `class` `sealed` -- The scopes that roles stand for ( [AccessRuleOptions.RoleScopes](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/accessruleoptions/properties.md#rolescopes)).
- [ServiceIdentity](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/serviceidentity.md) -- `class` `sealed` -- Who background work is: a name and the scopes it has. Open a service scope with one, and the requests sent in that scope are the service's.
- [ServiceIdentityServiceScopeExtensions](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/serviceidentityservicescopeextensions.md) -- `class` `static` -- Opens a service scope for work that has no user, and says who does it.
- [Streamed](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/streamed.md) -- `class` `static` -- A stream request.
- [WithoutResponse](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/withoutresponse.md) -- `class` `static` -- A request with no response.
- [WithResponse](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/withresponse.md) -- `class` `static` -- A request with a response.

### Rocket.Surgery.LaunchPad.Authorization.Joints

- [AuthorizationJoint](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/authorizationjoint.md) -- `class` `sealed` -- Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, the `Foundation.IIdempotencyScope` that keeps the stored answers of callers apart, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`
