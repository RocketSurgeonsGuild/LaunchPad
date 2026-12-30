# ValidatedMember Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedMember](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation/validatedmember.md)
- Kind: `Constructors`
- Members: `1`

A member and its rules.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## ValidatedMember(string, string[])

- Name: `Constructor(string, string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3784-merge.Sha.d5362c5a55bdd88df56417c1b69d0d0bdf1e37f1/foundation/src/Foundation/Validation/ValidationManifest.cs#L35-L45)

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
