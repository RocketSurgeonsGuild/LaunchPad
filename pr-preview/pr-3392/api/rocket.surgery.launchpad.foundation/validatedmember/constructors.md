# ValidatedMember Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedMember](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.foundation/validatedmember.md)
- Kind: `Constructors`
- Members: `1`

A member and its rules.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## ValidatedMember(string, string[])

- Name: `Constructor(string, string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.cdf7b38a8a5268222af9d9133cfcf0fd08e96fd0/src/Foundation/Validation/ValidationManifest.cs#L35-L45)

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
