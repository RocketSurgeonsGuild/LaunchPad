# RequireScopeAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1697`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3747-merge.Sha.4f280792f64bbc6e9004be5d37f1a901533d8404/foundation/src/Authorization/RequireScopeAttribute.cs)
- Inherits: [AccessRuleAttribute](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.authorization/accessruleattribute.md)
- Implements: `IAuthorizationRequirementData`

Only a caller with every scope it names may send the request.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class RequireScopeAttribute
    : Rocket.Surgery.LaunchPad.Authorization.AccessRuleAttribute,
      Microsoft.AspNetCore.Authorization.IAuthorizationRequirementData
{
    // ...
}
```

## Remarks

Scopes are read from the claims `scope` and `scp`, and compared exactly. A caller without any scope claim has the scopes its roles stand for ( [AccessRuleOptions.RoleScopes](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.authorization/accessruleoptions/properties.md#rolescopes)).

## Constructors

- [RequireScopeAttribute(string[])](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.authorization/requirescopeattribute/constructors.md#constructor-string) -- Only a caller with every scope it names may send the request.

## Properties

- [Scopes](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.authorization/requirescopeattribute/properties.md#scopes) : `IReadOnlyList<string>` `get` -- The scopes the caller needs, all of them.

## Methods

- [GetRequirements](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.authorization/requirescopeattribute/methods.md#getrequirements) : `IEnumerable<IAuthorizationRequirement>` -- Returns `Authorization.IAuthorizationRequirement` that should be satisfied for authorization.
- [ToString](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.authorization/requirescopeattribute/methods.md#tostring) : `string` -- The rule as it is written on the request, which the log and the metrics of a refusal name.

## Examples

```csharp
[RequireScope("rockets:write")]
public sealed record Request(RocketId Id) : IRequest<Result>;
```
