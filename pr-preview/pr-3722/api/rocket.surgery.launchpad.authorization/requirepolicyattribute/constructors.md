# RequirePolicyAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.authorization.md)
- Type: [RequirePolicyAttribute](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.authorization/requirepolicyattribute.md)
- Kind: `Constructors`
- Members: `1`

Only a caller who passes the ASP.NET Core policy of this name may send the request.

<a id="constructor"></a>
<a id="constructor-string"></a>

## RequirePolicyAttribute(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/foundation/src/Authorization/RequirePolicyAttribute.cs#L20-L24)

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
