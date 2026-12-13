# ValidatedMember Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3431/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedMember](/LaunchPad/pr-preview/pr-3431/api/rocket.surgery.launchpad.foundation/validatedmember.md)
- Kind: `Constructors`
- Members: `1`

A member and its rules.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## ValidatedMember(string, string[])

- Name: `Constructor(string, string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3431-merge.Sha.1d9195bdf7da54a0021591835c5de4ea0acb730d/src/Foundation/Validation/ValidationManifest.cs#L35-L45)

A member and its rules.

```csharp
public sealed class ValidatedMember
{
    public ValidatedMember(
        string name,
        params string[] rules)
    {
        // ...
    }
}
```

## Parameters

- `name` (`string`)
  The member's name.
- `rules` (`string[]`)
  The rules, each as its name and arguments: `MaxLength(30)`. `each` before one says it is about the items of a collection, `when` that it does not always reject the value: it is under a condition, or it is a warning.
