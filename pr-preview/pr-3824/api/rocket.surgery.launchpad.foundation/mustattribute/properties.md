# MustAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.foundation.md)
- Type: [MustAttribute](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.foundation/mustattribute.md)
- Kind: `Properties`
- Members: `1`

The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and returns `Boolean`, or a `ValueTask<bool>` for an asynchronous rule.

<a id="method"></a>

## Method

- Name: `Method`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3824-merge.Sha.cc3ffe286a54a8f5c29f170cbd2adbd730f9244c/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L351)

The method's name.

```csharp
public string Method { get; }
```
