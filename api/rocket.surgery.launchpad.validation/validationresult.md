# ValidationResult

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-beta.493`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/ValidationResult.cs)
- Implements: `IEquatable<ValidationResult>`

What validating a value found: every rule it did not meet. A result with no [ValidationSeverity.Error](/LaunchPad/api/rocket.surgery.launchpad.validation/validationseverity/fields.md) is valid, whatever warnings and information it carries.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed readonly struct ValidationResult
    : System.IEquatable<Rocket.Surgery.LaunchPad.Validation.ValidationResult>
{
    // ...
}
```

## Constructors

- [ValidationResult(ImmutableArray<ValidationFailure>)](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/constructors.md#constructor-immutablearray-validationfailure) -- Creates a result from the failures found.

## Properties

- [Errors](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/properties.md#errors) : [IEnumerable<ValidationFailure>](/LaunchPad/api/rocket.surgery.launchpad.validation/validationfailure.md) `get` -- The failures that are errors.
- [Failures](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/properties.md#failures) : `ImmutableArray<ValidationFailure>` `get` -- Every failure, of any severity, in the order the rules ran.
- [IsInvalid](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/properties.md#isinvalid) : `bool` `get` -- Whether any failure is an [ValidationSeverity.Error](/LaunchPad/api/rocket.surgery.launchpad.validation/validationseverity/fields.md).
- [IsValid](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/properties.md#isvalid) : `bool` `get` -- Whether no failure is an [ValidationSeverity.Error](/LaunchPad/api/rocket.surgery.launchpad.validation/validationseverity/fields.md).
- [Valid](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/properties.md#valid) : [ValidationResult](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult.md) `static` `get` -- A result with no failures.

## Methods

- [Equals(ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/methods.md#equals-validationresult) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [Equals(object)](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/methods.md#equals-object) : `bool` -- Indicates whether this instance and a specified object are equal.
- [GetHashCode](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/methods.md#gethashcode) : `int` -- Returns the hash code for this instance.
- [op_Equality(ValidationResult, ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/methods.md#op-equality-validationresult-validationresult) : `bool` `static`
- [op_Inequality(ValidationResult, ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/methods.md#op-inequality-validationresult-validationresult) : `bool` `static`
- [ThrowIfInvalid](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/methods.md#throwifinvalid) : [ValidationResult](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult.md) -- Throws when the value was not valid.
- [ToString](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult/methods.md#tostring) : `string` -- Returns the fully qualified type name of this instance.
