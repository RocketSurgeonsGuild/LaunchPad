# ValidationResult

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationResult.cs)
- Implements: `IEquatable<ValidationResult>`

What validating a value found: every rule it did not meet. A result with no [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md) is valid, whatever warnings and information it carries.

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

- [ValidationResult(ImmutableArray<ValidationFailure>)](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/constructors.md#constructor-immutablearray-validationfailure) -- Creates a result from the failures found.

## Properties

- [Errors](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/properties.md#errors) : [IEnumerable<ValidationFailure>](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationfailure.md) `get` -- The failures that are errors.
- [Failures](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/properties.md#failures) : `ImmutableArray<ValidationFailure>` `get` -- Every failure, of any severity, in the order the rules ran.
- [IsInvalid](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/properties.md#isinvalid) : `bool` `get` -- Whether any failure is an [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md).
- [IsValid](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/properties.md#isvalid) : `bool` `get` -- Whether no failure is an [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md).
- [Valid](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/properties.md#valid) : [ValidationResult](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult.md) `static` `get` -- A result with no failures.

## Methods

- [Equals(ValidationResult)](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/methods.md#equals-validationresult) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [Equals(object)](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/methods.md#equals-object) : `bool` -- Indicates whether this instance and a specified object are equal.
- [GetHashCode](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/methods.md#gethashcode) : `int` -- Returns the hash code for this instance.
- [op_Equality(ValidationResult, ValidationResult)](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/methods.md#op-equality-validationresult-validationresult) : `bool` `static`
- [op_Inequality(ValidationResult, ValidationResult)](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/methods.md#op-inequality-validationresult-validationresult) : `bool` `static`
- [ThrowIfInvalid](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/methods.md#throwifinvalid) : [ValidationResult](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult.md) -- Throws when the value was not valid.
- [ToString](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/methods.md#tostring) : `string` -- Returns the fully qualified type name of this instance.
- [ToUnprocessableEntity](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult/methods.md#tounprocessableentity) : [UnprocessableEntity](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/unprocessableentity.md) -- The error case a request that was not valid is answered with: the errors, by the path of their member and in the order the rules ran. Warnings and information are not in it.
