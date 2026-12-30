# RoleScopes

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1497`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3694-merge.Sha.f294745e1732877c6cea55251d75dd242f080928/src/Authorization/RoleScopes.cs)

The scopes that roles stand for ( [AccessRuleOptions.RoleScopes](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.authorization/accessruleoptions/properties.md#rolescopes)).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class RoleScopes
{
    // ...
}
```

## Methods

- [Add(string, string[])](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.authorization/rolescopes/methods.md#add-string-string) : [RoleScopes](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.authorization/rolescopes.md) -- Lets a role stand for scopes, beside the ones it stands for already.
