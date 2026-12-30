# RequirePolicyAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequirePolicyAttribute](/LaunchPad/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller who passes the ASP.NET Core policy of this name may send the request.

<a id="policy"></a>

## Policy

- Name: `Policy`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.4b0982dd59cf96ac5c7c737b910d0610262bbca3/src/Authorization/RequirePolicyAttribute.cs#L29)

The name of the policy.

```csharp
public string Policy { get; }
```
