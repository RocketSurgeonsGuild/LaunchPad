# GeneratedRuleAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation.md)
- Type: [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/generatedruleattribute.md)
- Kind: `Constructors`
- Members: `1`

On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the member's value, then the values of the members named by [GeneratedRuleAttribute.Reads](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/generatedruleattribute/properties.md#reads), then the [ValidationSink](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/validationsink.md).

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## GeneratedRuleAttribute(string, string[])

- Name: `Constructor(string, string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3382-merge.Sha.467185d771328819bd5d4fa02bf7612599b83795/src/Validation/GeneratedValidatorAttribute.cs#L30-L45)

On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the member's value, then the values of the members named by [GeneratedRuleAttribute.Reads](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/generatedruleattribute/properties.md#reads), then the [ValidationSink](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/validationsink.md).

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
