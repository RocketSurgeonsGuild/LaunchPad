# GeneratedRuleAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation.md)
- Type: [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md)
- Kind: `Constructors`
- Members: `1`

On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the whole value if [GeneratedRuleAttribute.ReadsValue](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#readsvalue) says so, then the member's value (unless the rules are about the whole value, and [GeneratedRuleAttribute.Member](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#member) is empty), then the values of the members named by [GeneratedRuleAttribute.Reads](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#reads), then the [ValidationSink](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/validationsink.md): by reference, or by value with a cancellation token when the method is asynchronous and returns it.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## GeneratedRuleAttribute(string, string[])

- Name: `Constructor(string, string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L32-L47)

On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the whole value if [GeneratedRuleAttribute.ReadsValue](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#readsvalue) says so, then the member's value (unless the rules are about the whole value, and [GeneratedRuleAttribute.Member](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#member) is empty), then the values of the members named by [GeneratedRuleAttribute.Reads](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#reads), then the [ValidationSink](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/validationsink.md): by reference, or by value with a cancellation token when the method is asynchronous and returns it.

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
