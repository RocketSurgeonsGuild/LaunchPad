# AccessRuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1750`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/Authorization/AccessRuleAttribute.cs)
- Inherits: `Attribute`

States who may send a request. It is the base of [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md), [RequireAnyScopeAttribute](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md), [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md) and [RequireSignedInAttribute](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.authorization/requiresignedinattribute.md).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public abstract class AccessRuleAttribute
    : System.Attribute
{
    // ...
}
```

## Remarks

The rules of a request are stacked and all of them must pass, those of its base classes too. Every rule needs a caller who is signed in. A request that states none is refused, unless it says [AllowAnonymousRequestAttribute](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.authorization/allowanonymousrequestattribute.md).

A rule is also a type of ASP.NET Core's authorization ( `IAuthorizationRequirementData`, or `IAuthorizeData` for a policy), and `IAuthorizationService` decides whether it is met.

## Methods

- [ToString](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.authorization/accessruleattribute/methods.md#tostring) : `string` `abstract` -- The rule as it is written on the request, which the log and the metrics of a refusal name.
