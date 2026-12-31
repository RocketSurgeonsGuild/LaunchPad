# GeneratedRuleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1777`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs)
- Inherits: `Attribute`

On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the whole value if [GeneratedRuleAttribute.ReadsValue](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#readsvalue) says so, then the member's value (unless the rules are about the whole value, and [GeneratedRuleAttribute.Member](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#member) is empty), then the values of the members named by [GeneratedRuleAttribute.Reads](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#reads), then the [ValidationSink](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/validationsink.md): by reference, or by value with a cancellation token when the method is asynchronous and returns it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class GeneratedRuleAttribute
    : System.Attribute
{
    // ...
}
```

## Constructors

- [GeneratedRuleAttribute(string, string[])](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/constructors.md#constructor-string-string) -- On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the whole value if [GeneratedRuleAttribute.ReadsValue](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#readsvalue) says so, then the member's value (unless the rules are about the whole value, and [GeneratedRuleAttribute.Member](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#member) is empty), then the values of the members named by [GeneratedRuleAttribute.Reads](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#reads), then the [ValidationSink](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/validationsink.md): by reference, or by value with a cancellation token when the method is asynchronous and returns it.

## Properties

- [DeclaredBy](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#declaredby) : `string?` `get; init` -- The name of the function or class validator method the rules were read from. Its value says little; that the generated code names the method is what tells the compiler, and a formatter, that a private `Validate` nobody calls is used.
- [Member](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#member) : `string` `get` -- The member's name.
- [Reads](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#reads) : `string[]` `get; init` -- The other members of the value the rules read, in the order the method takes them.
- [ReadsValue](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#readsvalue) : `bool` `get; init` -- Whether the method takes the whole value first: a rule that calls a method of the value needs it.
- [Rules](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#rules) : `IReadOnlyList<string>` `get` -- The rules.
