# ValidatedRule

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/foundation/src/Foundation/Validation/ValidationManifest.cs)
- Implements: `IEquatable<ValidatedRule>`

One rule of a member.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed record ValidatedRule
    : System.IEquatable<Rocket.Surgery.LaunchPad.Validation.ValidatedRule>
{
    // ...
}
```

## Constructors

- [ValidatedRule(string, IReadOnlyList<string>, bool, bool)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/constructors.md#constructor-string-ireadonlylist-string-bool-bool) -- One rule of a member.

## Properties

- [Arguments](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/properties.md#arguments) : `IReadOnlyList<string>` `get; init` -- Its arguments as they were written: a number, a string in quotes, or an expression.
- [ForEachItem](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/properties.md#foreachitem) : `bool` `get; init` -- Whether the rule is about each item of the member, a collection.
- [IsConditional](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/properties.md#isconditional) : `bool` `get; init` -- Whether a value that does not meet the rule may still be accepted: the rule has a condition, or is not an error.
- [Name](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/properties.md#name) : `string` `get; init` -- The rule: `MaxLength`.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#clone) : [ValidatedRule](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- [Deconstruct(string, IReadOnlyList<string>, bool, bool)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#deconstruct-string-ireadonlylist-string-bool-bool)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(ValidatedRule?)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#equals-validatedrule) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(ValidatedRule?, ValidatedRule?)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#op-equality-validatedrule-validatedrule) : `bool` `static`
- [op_Inequality(ValidatedRule?, ValidatedRule?)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#op-inequality-validatedrule-validatedrule) : `bool` `static`
- [Parse(string)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#parse-string) : [ValidatedRule](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule.md) `static` -- Reads a rule as the manifest states it.
- [ToString](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#tostring) : `string` -- Returns a string that represents the current object.
- [TryGetNumber(int, double)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#trygetnumber-int-double) : `bool` -- Reads an argument that is a number.
- [TryGetText(int, string)](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/validatedrule/methods.md#trygettext-int-string) : `bool` -- Reads an argument that is text in quotes.
