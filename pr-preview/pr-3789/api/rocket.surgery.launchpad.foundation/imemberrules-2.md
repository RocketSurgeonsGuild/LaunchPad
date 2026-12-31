# IMemberRules<T, TMember>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1767`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3789-merge.Sha.1a8357423d761ab395d59438e3f3cccb201ed995/foundation/src/Foundation/Validation/IMemberRules.cs)

The rules of one member of `T`, in the order they are declared. The built-in rules are extension methods ( [MemberRulesExtensions](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/memberrulesextensions.md)), and an application adds its own with [ValidationRuleAttribute](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/validationruleattribute.md).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public interface IMemberRules<T, TMember>
{
    // ...
}
```

## Type Parameters

- `T` -- The type the rules are for.
- `TMember` -- The member's type. A rule declared for a type applies to the members of every type that converts to it.

## Methods

- [Must(Func<TMember, bool>)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#must-func-tmember-bool) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- A rule of the application's own, over the member's value.
- [Must(Func<T, TMember, bool>)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#must-func-t-tmember-bool) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- A rule of the application's own, over the whole value and the member's value.
- [MustAsync(Func<TMember, CancellationToken, ValueTask<bool>>)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#mustasync-func-tmember-cancellationtoken-valuetask-bool) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- An asynchronous rule of the application's own, over the member's value. A type with one is validated asynchronously only.
- [MustAsync(Func<T, TMember, CancellationToken, ValueTask<bool>>)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#mustasync-func-t-tmember-cancellationtoken-valuetask-bool) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- An asynchronous rule of the application's own, over the whole value and the member's value.
- [StopOnFailure](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#stoponfailure) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- The member's rules stop at the first one that fails.
- [Unless(Func<T, bool>)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#unless-func-t-bool) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- The rules declared so far for the member apply only when a condition does not hold.
- [ValidateNested](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#validatenested) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- Validates the member with the validator of its own type, and puts its failures under the member.
- [ValidateWith](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#validatewith) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- Validates the member with a validator named here.
- [When(Func<T, bool>)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#when-func-t-bool) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- The rules declared so far for the member apply only when a condition holds.
- [WithCode(string)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#withcode-string) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- The code of the rule before.
- [WithMessage(string)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#withmessage-string) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- The message of the rule before, with `{Name}`, `{Value}` and the rule's own placeholders.
- [WithName(string)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#withname-string) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- What the messages of the member's rules call it, in place of its name.
- [WithSeverity(ValidationSeverity)](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2/methods.md#withseverity-validationseverity) : [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) `abstract` -- The severity of the rule before.
