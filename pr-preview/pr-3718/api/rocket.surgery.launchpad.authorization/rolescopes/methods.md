# RoleScopes Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.authorization.md)
- Type: [RoleScopes](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.authorization/rolescopes.md)
- Kind: `Methods`
- Members: `1`

The scopes that roles stand for ( [AccessRuleOptions.RoleScopes](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.authorization/accessruleoptions/properties.md#rolescopes)).

<a id="add"></a>
<a id="add-string-string"></a>

## Add(string, string[])

- Name: `Add(string, string[])`
- Returns: [RoleScopes](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.authorization/rolescopes.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Authorization/RoleScopes.cs#L24-L31)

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

[RoleScopes](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.authorization/rolescopes.md) -- The list, for the next role.

## Exceptions

- `ArgumentException` -- The role is blank, there is no scope, or a scope is blank or has white space in it.
