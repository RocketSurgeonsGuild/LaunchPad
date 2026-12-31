# RequireAnyScopeAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1582`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.ced9bc58e70ba1df97876bfad26b436b73d87fdb/foundation/src/Authorization/RequireAnyScopeAttribute.cs)
- Inherits: [AccessRuleAttribute](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.authorization/accessruleattribute.md)
- Implements: `IAuthorizationRequirementData`

Only a caller with at least one of the scopes it names may send the request.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class RequireAnyScopeAttribute
    : Rocket.Surgery.LaunchPad.Authorization.AccessRuleAttribute,
      Microsoft.AspNetCore.Authorization.IAuthorizationRequirementData
{
    // ...
}
```

## Remarks

Scopes are read as for [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md).

## Constructors

- [RequireAnyScopeAttribute(string[])](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute/constructors.md#constructor-string) -- Only a caller with at least one of the scopes it names may send the request.

## Properties

- [Scopes](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute/properties.md#scopes) : `IReadOnlyList<string>` `get` -- The scopes of which the caller needs one.

## Methods

- [GetRequirements](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute/methods.md#getrequirements) : `IEnumerable<IAuthorizationRequirement>` -- Returns `Authorization.IAuthorizationRequirement` that should be satisfied for authorization.
- [ToString](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute/methods.md#tostring) : `string` -- The rule as it is written on the request, which the log and the metrics of a refusal name.
