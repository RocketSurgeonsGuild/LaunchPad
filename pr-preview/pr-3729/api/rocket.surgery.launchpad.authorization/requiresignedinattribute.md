# RequireSignedInAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1601`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/foundation/src/Authorization/RequireSignedInAttribute.cs)
- Inherits: [AccessRuleAttribute](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization/accessruleattribute.md)
- Implements: `IAuthorizationRequirementData`

Any caller who is signed in may send the request, a service identity too.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class RequireSignedInAttribute
    : Rocket.Surgery.LaunchPad.Authorization.AccessRuleAttribute,
      Microsoft.AspNetCore.Authorization.IAuthorizationRequirementData
{
    // ...
}
```

## Remarks

It isn't ASP.NET Core's default policy. An application whose default policy asks for more than a sign-in, such as a tenant, gives that policy a name and uses [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md).

## Constructors

- [RequireSignedInAttribute](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization/requiresignedinattribute/constructors.md#constructor)

## Methods

- [GetRequirements](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization/requiresignedinattribute/methods.md#getrequirements) : `IEnumerable<IAuthorizationRequirement>` -- Returns `Authorization.IAuthorizationRequirement` that should be satisfied for authorization.
- [ToString](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization/requiresignedinattribute/methods.md#tostring) : `string` -- The rule as it is written on the request, which the log and the metrics of a refusal name.
