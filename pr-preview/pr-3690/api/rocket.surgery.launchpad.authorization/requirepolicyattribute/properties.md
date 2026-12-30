# RequirePolicyAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3690/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3690/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller who passes the ASP.NET Core policy of this name may send the request.

<a id="policy"></a>

## Policy

- Name: `Policy`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3690-merge.Sha.216ce7ed068585fa753f9cb2b8c7cc1e8a08f9f5/src/Authorization/RequirePolicyAttribute.cs#L29)

The name of the policy.

```csharp
public string Policy { get; }
```
