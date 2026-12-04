# IValidationBuilder<T>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1329`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3393-merge.Sha.ba76dcd4f69892f3602c7c515d5e9ca740292721/src/Validation/IValidationBuilder.cs)

Declares the rules of `T` in a `Validate` function or an `Validation.IValidatorDefinition`1`. Nothing implements it: the generator reads the calls made on it and writes the checks they describe.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public interface IValidationBuilder<T>
{
    // ...
}
```

## Type Parameters

- `T` -- The type the rules are for.

## Methods

- [Ensure(Func<T, TMember>)](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/ivalidationbuilder-1/methods.md#ensure-func-t-tmember) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/imemberrules-2.md) `abstract` -- Starts the rules of one member, or of the whole value with `x => x`.
- [EnsureEach(Func<T, IEnumerable<TItem>>)](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/ivalidationbuilder-1/methods.md#ensureeach-func-t-ienumerable-titem) : `IMemberRules<T, TItem>` `abstract` -- Starts the rules of each item of a collection.
- [EnsureEach(Func<T, IEnumerable<TItem>>, Action<IValidationBuilder<TItem>>)](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/ivalidationbuilder-1/methods.md#ensureeach-func-t-ienumerable-titem-action-ivalidationbuilder-titem) `abstract` -- Declares the rules of each item of a collection, member by member.
- [Include](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/ivalidationbuilder-1/methods.md#include) `abstract` -- Applies the rules of another type to the members `T` shares with it by name and type.
- [Unless(Func<T, bool>, Action<IValidationBuilder<T>>)](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/ivalidationbuilder-1/methods.md#unless-func-t-bool-action-ivalidationbuilder-t) `abstract` -- Declares rules that apply only when a condition does not hold.
- [When(Func<T, bool>, Action<IValidationBuilder<T>>)](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/ivalidationbuilder-1/methods.md#when-func-t-bool-action-ivalidationbuilder-t) `abstract` -- Declares rules that apply only when a condition holds.
