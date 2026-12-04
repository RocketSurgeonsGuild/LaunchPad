# GeneratedRuleAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation.md)
- Type: [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/generatedruleattribute.md)
- Kind: `Constructors`
- Members: `1`

On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the whole value if [GeneratedRuleAttribute.ReadsValue](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/generatedruleattribute/properties.md#readsvalue) says so, then the member's value (unless the rules are about the whole value, and [GeneratedRuleAttribute.Member](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/generatedruleattribute/properties.md#member) is empty), then the values of the members named by [GeneratedRuleAttribute.Reads](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/generatedruleattribute/properties.md#reads), then the [ValidationSink](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationsink.md): by reference, or by value with a cancellation token when the method is asynchronous and returns it.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## GeneratedRuleAttribute(string, string[])

- Name: `Constructor(string, string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/GeneratedValidatorAttribute.cs#L32-L47)

On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the whole value if [GeneratedRuleAttribute.ReadsValue](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/generatedruleattribute/properties.md#readsvalue) says so, then the member's value (unless the rules are about the whole value, and [GeneratedRuleAttribute.Member](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/generatedruleattribute/properties.md#member) is empty), then the values of the members named by [GeneratedRuleAttribute.Reads](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/generatedruleattribute/properties.md#reads), then the [ValidationSink](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationsink.md): by reference, or by value with a cancellation token when the method is asynchronous and returns it.

```csharp
public sealed class GeneratedRuleAttribute
{
    public GeneratedRuleAttribute(
        string member,
        params string[] rules)
    {
        // ...
    }
}
```

## Parameters

- `member` (`string`)
  The member's name.
- `rules` (`string[]`)
  The rules, each as its name and its constant arguments: `MaxLength(30)`.
