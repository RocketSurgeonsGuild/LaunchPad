# RequireSignedInAttribute Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequireSignedInAttribute](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.authorization/requiresignedinattribute.md)
- Kind: `Methods`
- Members: `2`

Any caller who is signed in may send the request, a service identity too.

<a id="getrequirements"></a>

## GetRequirements

- Name: `GetRequirements`
- Returns: `IEnumerable<IAuthorizationRequirement>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3796-merge.Sha.f00a50cf820ceb5e7d1d3c77b38f2323a7174728/foundation/src/Authorization/RequireSignedInAttribute.cs#L17)

Returns `Authorization.IAuthorizationRequirement` that should be satisfied for authorization.

```csharp
public sealed class RequireSignedInAttribute
{
    public IEnumerable<IAuthorizationRequirement> GetRequirements()
    {
        // ...
    }
}
```

## Returns

`IEnumerable<IAuthorizationRequirement>` -- `Authorization.IAuthorizationRequirement` used for authorization.

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3796-merge.Sha.f00a50cf820ceb5e7d1d3c77b38f2323a7174728/foundation/src/Authorization/RequireSignedInAttribute.cs#L20)

The rule as it is written on the request, which the log and the metrics of a refusal name.

```csharp
public sealed class RequireSignedInAttribute
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- The rule.
