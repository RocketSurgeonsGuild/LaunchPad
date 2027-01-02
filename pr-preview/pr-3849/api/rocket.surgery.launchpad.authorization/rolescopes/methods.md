# RoleScopes Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization.md)
- Type: [RoleScopes](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/rolescopes.md)
- Kind: `Methods`
- Members: `1`

The scopes that roles stand for ( [AccessRuleOptions.RoleScopes](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/accessruleoptions/properties.md#rolescopes)).

<a id="add"></a>
<a id="add-string-string"></a>

## Add(string, string[])

- Name: `Add(string, string[])`
- Returns: [RoleScopes](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/rolescopes.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Authorization/RoleScopes.cs#L24-L31)

Lets a role stand for scopes, beside the ones it stands for already.

```csharp
public sealed class RoleScopes
{
    public RoleScopes Add(
        string role,
        params string[] scopes)
    {
        // ...
    }
}
```

## Parameters

- `role` (`string`)
  The role, compared exactly.
- `scopes` (`string[]`)
  The scopes, at least one.

## Returns

[RoleScopes](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/rolescopes.md) -- The list, for the next role.

## Exceptions

- `ArgumentException` -- The role is blank, there is no scope, or a scope is blank or has white space in it.
