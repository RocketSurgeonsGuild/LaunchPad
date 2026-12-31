# Rule

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1582`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.ced9bc58e70ba1df97876bfad26b436b73d87fdb/foundation/src/Foundation/Validation/Rules/Rule.cs)

The checks of the built-in rules. The generated validators call them; each returns whether the value meets the rule.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public static class Rule
{
    // ...
}
```

## Remarks

Except for [Rule.NotNull(T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#notnull-t), [Rule.NotEmpty(string?)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#notempty-string) and [Rule.NotEmpty(string?)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#notempty-string), a rule has nothing to say about a value that is `null`: it passes, and whether the value may be null is a rule of its own.

## Methods

- [EmailAddress(string?)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#emailaddress-string) : `bool` `static` -- The string has the shape of an email address: one `@`, with something on both sides of it.
- [Empty(string?)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#empty-string) : `bool` `static` -- The string is `null`, empty or white space.
- [Empty(T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#empty-t) : `bool` `static` -- The value is `null`, the default of its type, or a collection with no items.
- [Equal(T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#equal-t-t) : `bool` `static` -- The value equals `other`.
- [ExclusiveBetween(T, T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#exclusivebetween-t-t-t-1m27btu) : `bool` `static` -- The value is between `min` and `max`, neither of which it may equal.
- [ExclusiveBetween(T?, T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#exclusivebetween-t-t-t-12re4i1) : `bool` `static`
- [GreaterThan(T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#greaterthan-t-t-s0u2df) : `bool` `static` -- The value is greater than `other`.
- [GreaterThan(T?, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#greaterthan-t-t-1n74y9s) : `bool` `static`
- [GreaterThanOrEqualTo(T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#greaterthanorequalto-t-t-19ghwnn) : `bool` `static` -- The value is greater than or equal to `other`.
- [GreaterThanOrEqualTo(T?, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#greaterthanorequalto-t-t-1gkwbm8) : `bool` `static`
- [InclusiveBetween(T, T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#inclusivebetween-t-t-t-pi8cpo) : `bool` `static` -- The value is between `min` and `max`, either of which it may equal.
- [InclusiveBetween(T?, T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#inclusivebetween-t-t-t-1r7j01v) : `bool` `static`
- [IsInEnum(T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#isinenum-t-ohlndy) : `bool` `static` -- The value is one the enumeration names.
- [IsInEnum(T?)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#isinenum-t-18vp85x) : `bool` `static`
- [Length(string?, int, int)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#length-string-int-int) : `bool` `static` -- The string has between `min` and `max` characters.
- [Length(T, int, int)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#length-t-int-int) : `bool` `static` -- The collection has between `min` and `max` items.
- [LessThan(T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#lessthan-t-t-4itwz6) : `bool` `static` -- The value is less than `other`.
- [LessThan(T?, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#lessthan-t-t-1uke253) : `bool` `static`
- [LessThanOrEqualTo(T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#lessthanorequalto-t-t-1jf4yuw) : `bool` `static` -- The value is less than or equal to `other`.
- [LessThanOrEqualTo(T?, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#lessthanorequalto-t-t-iau59h) : `bool` `static`
- [Matches(string?, Regex)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#matches-string-regex) : `bool` `static` -- The string matches a regular expression.
- [MatchesInTime(string?, Regex)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#matchesintime-string-regex) : `bool` `static` -- The check of the `Matches` rule: a pattern that takes longer than it may ( [ValidationLimits.MaxPatternTime](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxpatterntime)) has failed. An answer of `false` can so mean that nothing is known. In your own code use [Rule.Matches(string?, Regex)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#matches-string-regex), which throws then.
- [MaxLength(string?, int)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#maxlength-string-int) : `bool` `static` -- The string has at most `max` characters.
- [MaxLength(T, int)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#maxlength-t-int) : `bool` `static` -- The collection has at most `max` items.
- [MinLength(string?, int)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#minlength-string-int) : `bool` `static` -- The string has at least `min` characters.
- [MinLength(T, int)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#minlength-t-int) : `bool` `static` -- The collection has at least `min` items.
- [NotDefault(T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#notdefault-t) : `bool` `static` -- The value is not the default of its type: an id that was never assigned, a date that was never set.
- [NotEmpty(string?)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#notempty-string) : `bool` `static` -- The string is not `null`, empty or white space.
- [NotEmpty(T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#notempty-t) : `bool` `static` -- The value is not `null`, not the default of its type, and not a collection with no items.
- [NotEqual(T, T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#notequal-t-t) : `bool` `static` -- The value does not equal `other`.
- [NotNull(T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#notnull-t) : `bool` `static` -- The value is not `null`.
- [Null(T)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#null-t) : `bool` `static` -- The value is `null`.
- [PrecisionScale(decimal, int, int)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#precisionscale-decimal-int-int-slhst) : `bool` `static` -- The number has at most `precision` digits, at most `scale` of them after the decimal point. Trailing zeros count as they are written.
- [PrecisionScale(decimal?, int, int)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#precisionscale-decimal-int-int-j23odg) : `bool` `static` -- The number has at most `precision` digits, at most `scale` of them after the decimal point. Trailing zeros count as they are written.
- [Url(string?)](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.foundation/rule/methods.md#url-string) : `bool` `static` -- The string is an absolute `http` or `https` URL.
