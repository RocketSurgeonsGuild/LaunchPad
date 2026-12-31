# ValidationError

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.738`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ae30436d5c5fae118a52ff70eb30877f431860ff/foundation/src/Foundation/Problems.cs)
- Implements: `IEquatable<ValidationError>`

One reason a request is not valid, as every transport tells its client: in the `Errors` of [Invalid](/LaunchPad/api/rocket.surgery.launchpad.foundation/invalid.md) and [UnprocessableEntity](/LaunchPad/api/rocket.surgery.launchpad.foundation/unprocessableentity.md), by the path of the member it is about.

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

- [ValidationError(string, string)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/constructors.md#constructor-string-string) -- One reason a request is not valid, as every transport tells its client: in the `Errors` of [Invalid](/LaunchPad/api/rocket.surgery.launchpad.foundation/invalid.md) and [UnprocessableEntity](/LaunchPad/api/rocket.surgery.launchpad.foundation/unprocessableentity.md), by the path of the member it is about.

## Properties

- [Arguments](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/properties.md#arguments) : `IReadOnlyDictionary<string, string>` `get; init` -- The values of the message's placeholders as text, by name, for a client that writes the message itself. The value the client sent is not among them, and one that is null is left out.
- [Code](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/properties.md#code) : `string` `get; init` -- What is wrong, for a program: it stays the same whatever the message says. For a rule of a validator, the rule's code ( `MaxLength`).
- [Message](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/properties.md#message) : `string` `get; init` -- What is wrong, for a person.

## Methods

- [<Clone>$](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#clone) : [ValidationError](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror.md)
- [Deconstruct(string, string)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#deconstruct-string-string)
- [Equals(object?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(ValidationError?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#equals-validationerror) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(ValidationError?, ValidationError?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#op-equality-validationerror-validationerror) : `bool` `static`
- [op_Inequality(ValidationError?, ValidationError?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#op-inequality-validationerror-validationerror) : `bool` `static`
- [ToString](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationerror/methods.md#tostring) : `string` -- Returns a string that represents the current object.
