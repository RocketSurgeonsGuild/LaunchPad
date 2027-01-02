# RoleScopes

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Authorization/RoleScopes.cs)

The scopes that roles stand for ( [AccessRuleOptions.RoleScopes](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/accessruleoptions/properties.md#rolescopes)).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class RoleScopes
{
    // ...
}
```

## Methods

- [Add(string, string[])](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/rolescopes/methods.md#add-string-string) : [RoleScopes](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/rolescopes.md) -- Lets a role stand for scopes, beside the ones it stands for already.
