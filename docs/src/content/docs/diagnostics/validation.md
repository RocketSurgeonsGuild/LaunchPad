---
title: Validation diagnostics
description: What LPAD3001 to LPAD3113 mean, which are about validation rules and the validators written from them.
---

These are about LaunchPad's [validation](../../concepts/validation/). The analyzers report LPAD3001 and LPAD3002. The generator reports the others, about rules it can't
write a validator for, or not all of it.

| ID                    | Severity | What is wrong                                        |
| --------------------- | -------- | ---------------------------------------------------- |
| [LPAD3001](#lpad3001) | Warning  | A member has a type with rules                       |
| [LPAD3002](#lpad3002) | Warning  | A rule is on a member of a type that isn't validated |
| [LPAD3101](#lpad3101) | Error    | A generic type has rules                             |
| [LPAD3102](#lpad3102) | Error    | The validator can't reach a type or a member         |
| [LPAD3103](#lpad3103) | Error    | A rule doesn't fit the type of its member            |
| [LPAD3104](#lpad3104) | Warning  | A DataAnnotations attribute isn't checked            |
| [LPAD3105](#lpad3105) | Error    | The argument of a rule isn't valid                   |
| [LPAD3106](#lpad3106) | Error    | A nested member can't be validated                   |
| [LPAD3107](#lpad3107) | Error    | A `Validate` body does more than declare rules       |
| [LPAD3108](#lpad3108) | Error    | A rule can't be read                                 |
| [LPAD3109](#lpad3109) | Error    | The type that declares rules isn't partial           |
| [LPAD3110](#lpad3110) | Error    | Rules can't be declared for the type                 |
| [LPAD3111](#lpad3111) | Error    | An argument has to be a constant                     |
| [LPAD3112](#lpad3112) | Warning  | The rules of a copied member are left behind         |
| [LPAD3113](#lpad3113) | Warning  | A pattern isn't published                            |

## LPAD3001

**Warning.** A type with rules has a member whose own type has rules, and nothing says whether they are checked. They aren't.

**To fix it:** add `[ValidateNested]` to check them, or `[SkipValidation]` to say that it is meant. There is a code fix for each.

## LPAD3002

**Warning.** A member has one of LaunchPad's rule attributes, and its type doesn't say `[Validate]`, so nothing checks the rule.

**To fix it:** add `[Validate]` to the type. The code fix does.

## LPAD3101

**Error.** A type with rules is generic or inside a generic type, which no validator is written for yet.

**To fix it:** declare the rules on a type that isn't generic.

## LPAD3102

**Error.** The validator is a class of its own, and the type, a type that contains it, or a member that has a rule or that a rule names is private or protected.

**To fix it:** make it `internal` or `public`.

## LPAD3103

**Error.** A rule can't check a value of the member's type, such as a length on a number.

**To fix it:** use a rule for the type. The message says what this one takes.

## LPAD3104

**Warning.** A `System.ComponentModel.DataAnnotations` attribute, or a setting of one, isn't compiled into the validator, so it isn't checked.

**To fix it:** use a rule of LaunchPad's, or write the check with `Must` in a `Validate` function.

## LPAD3105

**Error.** An argument of a rule attribute can't be used: it names no other member, can't be read as the member's type, or is missing.

**To fix it:** correct the argument. The message says what is wrong.

## LPAD3106

**Error.** A member says `[ValidateNested]` or `[ValidateWith<T>]`, and its type is none a validator is written for, such as a simple value, an enum or a type parameter.

**To fix it:** remove the attribute.

## LPAD3107

**Error.** A `Validate` body is read at build time and never runs, so it can hold nothing but calls on its builder.

**To fix it:** move the code into a `Must` or `When` lambda, which does run.

## LPAD3108

**Error.** A call on the builder isn't one the generator understands, such as one that is not written as a chain that starts with the builder.

**To fix it:** write it as the message says.

## LPAD3109

**Error.** The rules of a `Validate` function or a class validator are written into the type that has it, which isn't `partial`, is generic or can't be reached.

**To fix it:** make it `partial`, `public` or `internal`, and not generic.

## LPAD3110

**Error.** A `Validate` function is for a type that no validator is written for, such as a type parameter, an enum or a `Received<TEvent>` request.

**To fix it:** declare the rules for the type that has the values. A received event is not validated: its handler answers `Reject` for one it can't use.

## LPAD3111

**Error.** An argument is written into the validator when the project is built, and its value isn't known then.

**To fix it:** use a literal or a `const`.

## LPAD3112

**Warning.** `[InheritFrom]` or `Include<T>()` copies a member whose rules can't be checked for the type that takes it.

**To fix it:** declare them for that type, or leave the member out.

## LPAD3113

**Warning.** A pattern can't be said in ECMA-262, which the published documents use, so they leave it out. The value is still checked.

**To fix it:** write the pattern with what both have. A `[GeneratedRegex]` passed to `Matches` isn't published either, but says that you mean it. See [patterns](../../concepts/validation/#patterns).
