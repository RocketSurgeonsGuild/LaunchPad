# ValidationError

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/foundation/src/Foundation/Problems.cs)
- Implements: `IEquatable<ValidationError>`

One reason a request is not valid, as every transport tells its client: in the `Errors` of [Invalid](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/invalid.md) and [UnprocessableEntity](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/unprocessableentity.md), by the path of the member it is about.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed record ValidationError
    : System.IEquatable<Rocket.Surgery.LaunchPad.Foundation.ValidationError>
{
    // ...
}
```

## Constructors

- [ValidationError(string, string)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/constructors.md#constructor-string-string) -- One reason a request is not valid, as every transport tells its client: in the `Errors` of [Invalid](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/invalid.md) and [UnprocessableEntity](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/unprocessableentity.md), by the path of the member it is about.

## Properties

- [Arguments](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/properties.md#arguments) : `IReadOnlyDictionary<string, string>` `get; init` -- The values of the message's placeholders as text, by name, for a client that writes the message itself. The value the client sent is not among them, and one that is null is left out.
- [Code](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/properties.md#code) : `string` `get; init` -- What is wrong, for a program: it stays the same whatever the message says. For a rule of a validator, the rule's code ( `MaxLength`).
- [Message](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/properties.md#message) : `string` `get; init` -- What is wrong, for a person.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#clone) : [ValidationError](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror.md)
- [Deconstruct(string, string)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#deconstruct-string-string)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(ValidationError?)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#equals-validationerror) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(ValidationError?, ValidationError?)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#op-equality-validationerror-validationerror) : `bool` `static`
- [op_Inequality(ValidationError?, ValidationError?)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#op-inequality-validationerror-validationerror) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#tostring) : `string` -- Returns a string that represents the current object.
