# RequirePolicyAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md)
- Kind: `Constructors`
- Members: `1`

Only a caller who passes the ASP.NET Core policy of this name may send the request.

<a id="constructor"></a>
<a id="constructor-string"></a>

## RequirePolicyAttribute(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Authorization/RequirePolicyAttribute.cs#L20-L24)

Requires a policy.

```csharp
public sealed class RequirePolicyAttribute
{
    public RequirePolicyAttribute(
        string policy)
    {
        // ...
    }
}
```

## Parameters

- `policy` (`string`)
  The name the application registered the policy with.

## Exceptions

- `ArgumentException` -- The name is blank, which ASP.NET Core would read as its default policy.
