# RequireScopeAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3606/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3606/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller with every scope it names may send the request.

<a id="scopes"></a>

## Scopes

- Name: `Scopes`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3606-merge.Sha.d411230cad20b7802706c08cbffc461c59aa6e82/src/Authorization/RequireScopeAttribute.cs#L30)

The scopes the caller needs, all of them.

```csharp
public IReadOnlyList<string> Scopes { get; }
```
