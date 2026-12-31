# AccessRuleOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.authorization.md)
- Type: [AccessRuleOptions](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.authorization/accessruleoptions.md)
- Kind: `Properties`
- Members: `1`

How access rules are checked.

<a id="rolescopes"></a>

## RoleScopes

- Name: `RoleScopes`
- Modifiers: `get`
- Returns: [RoleScopes](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.authorization/rolescopes.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.325e27f9f669c94988a8755b4d0522b8c9a7c592/foundation/src/Authorization/AccessRuleOptions.cs#L20)

What roles stand for. It is empty by default.

```csharp
public RoleScopes RoleScopes { get; }
```

## Remarks

It counts only for a caller without any scope claim. Some token issuers leave that claim out when a client asked for no scope: a user's token without scopes then has everything the user's roles stand for. Don't use the list where the issuer does that and users have the listed roles.

## Examples

```csharp
services.Configure<AccessRuleOptions>(options => options.RoleScopes.Add("Rockets.Operator", "rockets:read", "rockets:write"));
```
