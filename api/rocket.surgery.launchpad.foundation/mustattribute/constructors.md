# MustAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [MustAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/mustattribute.md)
- Kind: `Constructors`
- Members: `1`

The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and returns `Boolean`, or a `ValueTask<bool>` for an asynchronous rule.

<a id="constructor"></a>
<a id="constructor-string"></a>

## MustAttribute(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ea7dcd9e006b61e4b9e3e9ee5fb2688319077ec1/src/Foundation/Validation/Rules/RuleAttributes.cs#L342-L347)

The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and returns `Boolean`, or a `ValueTask<bool>` for an asynchronous rule.

```csharp
public sealed class MustAttribute
{
    public MustAttribute(
        string method)
    {
        // ...
    }
}
```

## Parameters

- `method` (`string`)
  The method's name: `nameof(IsAssigned)`.
