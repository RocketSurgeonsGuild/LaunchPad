# ValidatedFields

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1686`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.423f6782f86523a0243f0f4410881d937240d9e9/foundation/src/Foundation/Validation/ValidatedFields.cs)

The fields of a value and of the objects in it that its validator validates, for a form: which object and member a failure's path ( `Stages[0].Thrust`) is about, and the rules of the field an input changed.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ValidatedFields
{
    // ...
}
```

## Remarks

The generated validators say which objects they validate ( `IValidateMembers`1.FindNested`), so nothing is found by reflection. The objects are those the value has when a nested one is first asked for: make a new one after a change.

## Methods

- [Add(string, object?, IValidator<T>)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/validatedfields/methods.md#add-string-object-ivalidator-t) -- Adds what a member holds that has a validator of its own: called by the generated validators.
- [Add(string, object?)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/validatedfields/methods.md#add-string-object) -- Adds what a member holds whose rules are declared for the member itself: called by the generated validators.
- [Add(string, IEnumerable<TItem>, Action<TItem, ValidatedFields>)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/validatedfields/methods.md#add-string-ienumerable-titem-action-titem-validatedfields) -- Adds the items of a member whose rules are declared for the member itself, and the collections in each: called by the generated validators.
- [AddHeld(string, object?, bool)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/validatedfields/methods.md#addheld-string-object-bool) -- Adds what a member of a view model holds, which is validated with the type the view model is of: called by the generated validators.
- [Find(object, string)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/validatedfields/methods.md#find-object-string) : [ValidatedField?](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/validatedfield.md) -- A field, to validate it alone.
- [Locate(string)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/validatedfields/methods.md#locate-string) : `(object Owner, string Member)` -- The object and member a failure is about.
