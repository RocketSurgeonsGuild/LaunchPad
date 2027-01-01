# ValidationFailure

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1587`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/foundation/src/Foundation/Validation/ValidationFailure.cs)
- Implements: `IEquatable<ValidationFailure>`

One rule a value did not meet.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed record ValidationFailure
    : System.IEquatable<Rocket.Surgery.LaunchPad.Validation.ValidationFailure>
{
    // ...
}
```

## Constructors

- [ValidationFailure(string, string, string, ValidationSeverity, ImmutableArray<KeyValuePair<string, object?>>)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/constructors.md#constructor-string-string-string-validationseverity-immutablearray-keyvaluepair-string-object) -- One rule a value did not meet.
- [ValidationFailure(string, string, string, ValidationSeverity)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/constructors.md#constructor-string-string-string-validationseverity) -- Creates a failure with no placeholder values.

## Properties

- [Arguments](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/properties.md#arguments) : `ImmutableArray<KeyValuePair<string, object?>>` `get; init` -- The values of the message's placeholders, by name, for a caller that writes the message itself.
- [Code](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/properties.md#code) : `string` `get; init` -- The rule's code, which stays the same whatever the message says: `MaxLength`.
- [Message](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/properties.md#message) : `string` `get; init` -- The message, with its placeholders filled in.
- [Path](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/properties.md#path) : `string` `get; init` -- The member the rule is about, from the validated value: `Stages[2].Thrust`. Empty for a rule about the whole value.
- [Severity](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/properties.md#severity) : [ValidationSeverity](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationseverity.md) `get; init` -- How serious the failure is.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/methods.md#clone) : [ValidationFailure](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure.md)
- [Deconstruct(string, string, string, ValidationSeverity, ImmutableArray<KeyValuePair<string, object?>>)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/methods.md#deconstruct-string-string-string-validationseverity-immutablearray-keyvaluepair-string-object)
- [Equals(ValidationFailure?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/methods.md#equals-validationfailure) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [Equals(object?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [GetHashCode](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(ValidationFailure?, ValidationFailure?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/methods.md#op-equality-validationfailure-validationfailure) : `bool` `static`
- [op_Inequality(ValidationFailure?, ValidationFailure?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/methods.md#op-inequality-validationfailure-validationfailure) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/methods.md#tostring) : `string` -- Returns a string that represents the current object.
- [ToValidationError](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationfailure/methods.md#tovalidationerror) : [ValidationError](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/validationerror.md) -- The failure as every transport tells its client: without the value, which the client sent, may be a password, and for a rule about the whole request is everything in it.
