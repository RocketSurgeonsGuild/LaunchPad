# RequireScopeAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireScopeAttribute](/LaunchPad/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller with every scope it names may send the request.

<a id="scopes"></a>

## Scopes

- Name: `Scopes`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.21fd031085f7e6f9ba8137d61d942b755ff43892/src/Authorization/RequireScopeAttribute.cs#L30)

The scopes the caller needs, all of them.

```csharp
public IReadOnlyList<string> Scopes { get; }
```
