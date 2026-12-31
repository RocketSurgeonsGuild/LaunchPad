# MustAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.foundation.md)
- Type: [MustAttribute](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.foundation/mustattribute.md)
- Kind: `Properties`
- Members: `1`

The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and returns `Boolean`, or a `ValueTask<bool>` for an asynchronous rule.

<a id="method"></a>

## Method

- Name: `Method`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3828-merge.Sha.0a3b373f2d96677d2345448485586ef7e60068b3/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L351)

The method's name.

```csharp
public string Method { get; }
```
