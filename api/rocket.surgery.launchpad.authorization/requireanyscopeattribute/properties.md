# RequireAnyScopeAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireAnyScopeAttribute](/LaunchPad/api/rocket.surgery.launchpad.authorization/requireanyscopeattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller with at least one of the scopes it names may send the request.

<a id="scopes"></a>

## Scopes

- Name: `Scopes`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.be8e9a7878d5fc35aa35b2f6d7f202854aa8975b/foundation/src/Authorization/RequireAnyScopeAttribute.cs#L21)

The scopes of which the caller needs one.

```csharp
public IReadOnlyList<string> Scopes { get; }
```
