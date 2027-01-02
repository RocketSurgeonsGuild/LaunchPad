# AccessRuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-beta.755`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/foundation/src/Authorization/AccessRuleAttribute.cs)
- Inherits: `Attribute`

States who may send a request. It is the base of [RequireScopeAttribute](/LaunchPad/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md), [RequireAnyScopeAttribute](/LaunchPad/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md), [RequirePolicyAttribute](/LaunchPad/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md) and [RequireSignedInAttribute](/LaunchPad/api/rocket.surgery.launchpad.authorization/requiresignedinattribute.md).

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

The rules of a request are stacked and all of them must pass, those of its base classes too. Every rule needs a caller who is signed in. A request that states none is refused, unless it says [AllowAnonymousRequestAttribute](/LaunchPad/api/rocket.surgery.launchpad.authorization/allowanonymousrequestattribute.md).

A rule is also a type of ASP.NET Core's authorization ( `IAuthorizationRequirementData`, or `IAuthorizeData` for a policy), and `IAuthorizationService` decides whether it is met.

## Methods

- [ToString](/LaunchPad/api/rocket.surgery.launchpad.authorization/accessruleattribute/methods.md#tostring) : `string` `abstract` -- The rule as it is written on the request, which the log and the metrics of a refusal name.
