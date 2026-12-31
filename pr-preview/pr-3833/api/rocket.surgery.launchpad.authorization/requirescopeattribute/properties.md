# RequireScopeAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireScopeAttribute](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.authorization/requirescopeattribute.md)
- Kind: `Properties`
- Members: `1`

Only a caller with every scope it names may send the request.

<a id="scopes"></a>

## Scopes

- Name: `Scopes`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3833-merge.Sha.f9f328a32093f2d7541f02a3c89d24434b1da161/foundation/src/Authorization/RequireScopeAttribute.cs#L30)

The scopes the caller needs, all of them.

```csharp
public IReadOnlyList<string> Scopes { get; }
```
