# ValidationSink

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1558`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3830-merge.Sha.1a61fa84154b543f7294911efabca922c99cd524/foundation/src/Foundation/Validation/ValidationSink.cs)

Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed struct ValidationSink
{
    // ...
}
```

## Remarks

A mutable struct: pass it by `ref`.

## Constructors

- [ValidationSink(IValidationMessageProvider?)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/constructors.md#constructor-ivalidationmessageprovider) -- Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

## Properties

- [Count](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/properties.md#count) : `int` `get` -- The number of failures added so far, of any severity, those included that didn't fit in the result. A chain that stops at its first failure compares it before and after a rule.
- [HasErrors](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/properties.md#haserrors) : `bool` `get` -- Whether an error has been added.
- [IsCut](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/properties.md#iscut) : `bool` `get` -- Whether there were more failures than [ValidationLimits.MaxFailures](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxfailures), so the result ends with an entry that says so.
- [IsDone](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/properties.md#isdone) : `bool` `get` -- Whether nothing that is still to be checked can change the answer: the value is rejected, and no more failures fit in the result. The generated validators ask before each member and each item of a collection.
- [Path](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/properties.md#path) : `string` `get` -- The path of the value being validated, which every failure's path starts with. Empty at the root.

## Methods

- [Add(string, string, string, ValidationSeverity, ReadOnlySpan<KeyValuePair<string, object?>>)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#add-string-string-string-validationseverity-readonlyspan-keyvaluepair-string-object) -- Adds a failure.
- [Add(ValidationFailure)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#add-validationfailure) -- Adds a failure that is already made. Its path is taken as it is. Where the result is full it is left out, unless it is the first error: that one takes the place of a warning.
- [Add(ValidationResult)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#add-validationresult) -- Adds the failures of another validation, each under the current path.
- [Argument(string, object?)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#argument-string-object) : `KeyValuePair<string, object?>` `static` -- The value of a message's placeholder.
- [Enter(string)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#enter-string) : `string` -- Moves into a member of the value being validated, so the failures added from here on are under it.
- [Enter(int)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#enter-int) : `string` -- Moves into an item of the collection being validated.
- [Leave(string)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#leave-string) -- Moves back to where [ValidationSink.Enter(string)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#enter-string) was called.
- [ToResult](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#toresult) : [ValidationResult](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/validationresult.md) -- The result of the validation.
