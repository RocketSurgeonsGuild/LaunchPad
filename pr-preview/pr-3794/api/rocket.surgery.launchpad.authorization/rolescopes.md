# RoleScopes

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3794-merge.Sha.62692baa2ca1ec8fe8c93736580a3c230de85c0a/foundation/src/Authorization/RoleScopes.cs)

The scopes that roles stand for ( [AccessRuleOptions.RoleScopes](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization/accessruleoptions/properties.md#rolescopes)).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class RoleScopes
{
    // ...
}
```

## Methods

- [Add(string, string[])](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization/rolescopes/methods.md#add-string-string) : [RoleScopes](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization/rolescopes.md) -- Lets a role stand for scopes, beside the ones it stands for already.
