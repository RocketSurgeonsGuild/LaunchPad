# RequirePolicyAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller who passes the ASP.NET Core policy of this name may send the request.

<a id="policy"></a>

## Policy

- Name: `Policy`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.c595880d89d2626669e342618b94c00ad97015ac/foundation/src/Authorization/RequirePolicyAttribute.cs#L29)

The name of the policy.

```csharp
public string Policy { get; }
```
