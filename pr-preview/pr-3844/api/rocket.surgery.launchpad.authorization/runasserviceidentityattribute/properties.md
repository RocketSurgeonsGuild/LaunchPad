# RunAsServiceIdentityAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.authorization.md)
- Type: [RunAsServiceIdentityAttribute](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.authorization/runasserviceidentityattribute.md)
- Kind: `Properties`
- Members: `2`

Names the service identity that the handler of a received event sends further requests as. Without it the handler has no caller, and whatever it sends that not everyone may send is refused.

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/foundation/src/Authorization/RunAsServiceIdentityAttribute.cs#L30)

The name of the service.

```csharp
public string Name { get; }
```

<a id="scopes"></a>

## Scopes

- Name: `Scopes`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/foundation/src/Authorization/RunAsServiceIdentityAttribute.cs#L35)

The scopes it has.

```csharp
public IReadOnlyList<string> Scopes { get; }
```
