# RequirePolicyAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1496`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3695-merge.Sha.6689e3fcbca95ec7f9d08516a79d0a72d079dd71/src/Authorization/RequirePolicyAttribute.cs)
- Inherits: [AccessRuleAttribute](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.authorization/accessruleattribute.md)
- Implements: `IAuthorizeData`

Only a caller who passes the ASP.NET Core policy of this name may send the request.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class RequirePolicyAttribute
    : Rocket.Surgery.LaunchPad.Authorization.AccessRuleAttribute,
      Microsoft.AspNetCore.Authorization.IAuthorizeData
{
    // ...
}
```

## Remarks

The policy looks at the caller alone: it gets no resource, so one that expects an `HttpContext` never passes. A policy that doesn't exist, or that names authentication schemes, refuses the request, and the log says so.

## Constructors

- [RequirePolicyAttribute(string)](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.authorization/requirepolicyattribute/constructors.md#constructor-string) -- Requires a policy.

## Properties

- [Policy](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.authorization/requirepolicyattribute/properties.md#policy) : `string` `get` -- The name of the policy.

## Methods

- [ToString](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.authorization/requirepolicyattribute/methods.md#tostring) : `string` -- The rule as it is written on the request, which the log and the metrics of a refusal name.
