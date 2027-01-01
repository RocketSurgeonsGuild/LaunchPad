# IValidateMembers<T>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.751`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/foundation/src/Foundation/Validation/IValidateMembers.cs)

Validates one member of a `T` at a time: what a form does when a field changes. Every generated validator is one.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public interface IValidateMembers<T>
{
    // ...
}
```

## Type Parameters

- `T` -- The type validated.

## Remarks

The rules checked are those declared for the member, with the member's current value. A member with no rules is valid. The view model of a `[Mutable]` type checks the rules of the type it is of this way without making one, so a rule that reads the whole value is left to the validation of the whole view model.

## Methods

- [FindNested(T, ValidatedFields)](/LaunchPad/api/rocket.surgery.launchpad.foundation/ivalidatemembers-1/methods.md#findnested-t-validatedfields) `virtual` -- Adds the objects in a value that are validated with it, so that a form can tell which input a failure is about. A validator that validates none adds nothing.
- [TryValidateMember(T, string, ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.foundation/ivalidatemembers-1/methods.md#tryvalidatemember-t-string-validationresult) : `bool` `abstract` -- Validates one member, if none of its rules waits.
- [ValidateMemberAsync(T, string, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.foundation/ivalidatemembers-1/methods.md#validatememberasync-t-string-cancellationtoken) : `ValueTask<ValidationResult>` `abstract` -- Validates one member.
