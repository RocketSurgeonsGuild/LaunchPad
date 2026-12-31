# RequirePolicyAttribute Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md)
- Kind: `Methods`
- Members: `1`

Only a caller who passes the ASP.NET Core policy of this name may send the request.

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.a2b2887b72623cf1d6a00ee8bb4802d94245bfda/foundation/src/Authorization/RequirePolicyAttribute.cs#L38)

The rule as it is written on the request, which the log and the metrics of a refusal name.

```csharp
public sealed class RequirePolicyAttribute
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- The rule.
