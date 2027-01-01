---
title: Domain primitives
description: What LPAD2001 to LPAD2105 mean, which are about how a domain primitive is declared and used.
---

These are about [domain primitives](../../concepts/domain-primitives/). The analyzers of `Rocket.Surgery.LaunchPad.Primitives` report LPAD2001 to LPAD2027, apart from
LPAD2024, which LaunchPad's own analyzer reports, as those of Primitives don't run in an application that only gets it through a library. The
generator reports LPAD2101 to LPAD2105: it can't complete such a type as it is written.

LPADSPR2001 is no diagnostic. It suppresses the compiler's CS0282 on a [record struct smart enum](../../concepts/domain-primitives/#smart-enums) that carries data.

## LPAD2001

**Error.** A domain primitive, or a type that contains one, isn't `partial`, so the rest of it can't be written.

**To fix it:** add `partial`. The code fix does.

## LPAD2002

**Error.** A domain primitive that is a record struct, a smart enum among them, isn't `readonly`.

**To fix it:** declare it `readonly partial record struct`. The code fix does.

## LPAD2003

**Error.** A domain primitive isn't a record, or a smart enum is neither a `closed partial class` nor a `readonly partial record struct`.

**To fix it:** declare it as the message says. The code fix does.

## LPAD2004

**Error.** The pattern of `[Regex]` is no regular expression.

**To fix it:** correct it. The message has what .NET says about it.

## LPAD2005

**Error.** A domain primitive has both `[LowerCase]` and `[UpperCase]`.

**To fix it:** remove one. The code fix does.

## LPAD2006

**Error.** A minimum is greater than its maximum, so no value is valid. Either can come from a rule, from the kind or from `LaunchPadPrimitivesMaxLength`.

**To fix it:** correct one of the two.

## LPAD2007

**Warning.** `default`, `new()` or `new T()` makes a struct domain primitive that no rule has checked.

**To fix it:** make it with `Create` or `TryCreate`.

## LPAD2008

**Error.** A property of a value object can be set after it was created.

**To fix it:** use `init`. The code fix does, unless something sets the property later.

## LPAD2009

**Warning.** A `[StringPrimitive]`, `[NumericPrimitive<T>]`, `[DatePrimitive]` or strong ID of a string has no rule that checks its value, so it accepts every value of the type it wraps.

**To fix it:** add a rule. A strong ID of a string needs a length, a pattern or a `[CustomValidator]`. For a date `PastOnly` or `FutureOnly` is one. The code fix adds `[NotEmpty]` to a `[StringPrimitive]`, and `LaunchPadPrimitivesNotEmpty` does it for a whole project.

## LPAD2010

**Warning.** A string is compared with a domain primitive whose value is a string, using `==` or `!=`.

**To fix it:** compare it with the primitive's `Value`, which the code fix does, or make a primitive from the string first.

## LPAD2011

**Warning.** A domain primitive whose value is a string is used where a `string` is expected.

**To fix it:** use its `Value`. The code fix does.

## LPAD2012

**Warning.** A public constructor makes a domain primitive without running its rules.

**To fix it:** make it private, which the code fix does, and use the generated `Create` and `TryCreate`.

## LPAD2013

**Info.** Two domain primitives have the same kind and the same rules, so one may be a copy of the other. Strong IDs, smart enums and value objects aren't compared.

**To fix it:** merge them if they are the same concept, and turn it off if they aren't.

## LPAD2014

**Info.** A domain primitive has more public members than one of its kind should need.

**To fix it:** move what isn't about its value to another type.

## LPAD2015

**Info.** A public member of a domain primitive has no XML documentation.

**To fix it:** document it. The code fix adds an empty comment.

## LPAD2016

**Info.** A method that makes a domain primitive has a name of its own.

**To fix it:** name it `Create`, `TryCreate`, `Parse` or `TryParse`. The code fix does.

## LPAD2017

**Error.** `LaunchPadPrimitivesExceptionType` names a type the project can't use: it isn't found, isn't accessible, is in two references, or isn't an exception with a constructor that takes the message.

**To fix it:** name another type, written as in C# (`Namespace.Outer.Inner`). See [settings](../../concepts/domain-primitives/#settings).

## LPAD2018

**Warning.** A property of a value object is an array or a collection that can be changed in place.

**To fix it:** use `ImmutableArray<T>` or another immutable collection.

## LPAD2019

**Error.** A domain primitive that is a record class isn't `sealed`, or a smart enum that is a class isn't `closed`.

**To fix it:** declare it `sealed partial record` or `closed partial class`. The code fix does.

## LPAD2020

**Error.** `PastOnly` or `FutureOnly` is set on a kind that is no point in time or date, such as a `Duration`, or both are set.

**To fix it:** remove the one that doesn't apply.

## LPAD2021

**Warning.** A domain primitive wraps a NodaTime type, and the project doesn't reference the package whose JSON converters it uses.

**To fix it:** add a `PackageReference` to `Rocket.Surgery.LaunchPad.NodaTime`.

## LPAD2022

**Warning.** A rule does nothing on a value of this kind: a rule for text on a number, a date or an ID that is a `Guid`, a range on text, bounds written as text on a number, a range of numbers on a date, or any rule on a smart enum or a value object.

**To fix it:** remove the rule, or use one for the kind.

## LPAD2023

**Info.** The pattern of a `[Regex]` without an error of its own is built when the application runs, and native AOT interprets it.

**To fix it:** declare it as a `[GeneratedRegex]` member. The code fix does.

## LPAD2024

**Error.** An application uses the domain primitives of its references with OpenAPI, HotChocolate, Entity Framework Core or Dapper, and doesn't reference Primitives itself. It gets none of the Joints that describe a domain primitive to them. Test projects aren't reported.

**To fix it:** add a `PackageReference` to `Rocket.Surgery.LaunchPad.Primitives` to the application.

## LPAD2025

**Warning.** A pattern can't be said in ECMA-262, which the published documents use, so they leave it out. The value is still checked.

**To fix it:** write the pattern with what both have, or turn this off where the documents needn't say it. See [patterns](../../concepts/domain-primitives/#patterns-and-the-published-documents).

## LPAD2026

**Warning.** A `[GeneratedRegex]` takes or rejects a value that its published pattern doesn't. The message names a value, if it finds one.

**To fix it:** write the pattern as the message suggests. See [patterns](../../concepts/domain-primitives/#patterns-and-the-published-documents).

## LPAD2027

**Error.** The project sets `LaunchPadEnablePrimitives` to `false` and declares a domain primitive, which gets no value, no rules and no converters. Or an application sets it and one of its libraries has domain primitives, which the application would then not describe to OpenAPI, Entity Framework Core and the others.

**To fix it:** remove the setting, or the domain primitive. See [turning features off](../../concepts/launchpad-sdk/#turning-features-off).

## LPAD2101

**Error.** The attribute doesn't take this type of value, such as a strong ID of a `double`, or the project doesn't reference the type of a date's `Kind`.

**To fix it:** use a type the message names, or reference NodaTime for one of its types.

## LPAD2102

**Error.** A type has more than one primitive attribute.

**To fix it:** keep one: a domain primitive has one kind.

## LPAD2103

**Error.** An argument or a declaration isn't valid: a `GuidVersion` other than 4 or 7 or on an ID that isn't a `Guid`, a `Kind` the attribute doesn't take, a domain primitive in a generic type, a value object without values, one of `[Money]` or a range named like its values, or a field of a smart enum that is no member of it.

**To fix it:** the message says what is wrong. For a smart enum see [smart enums](../../concepts/domain-primitives/#smart-enums).

## LPAD2104

**Error.** A member of a smart enum that is a class isn't made with its own class, which the generator writes.

**To fix it:** make it with `new` of its name and an underscore: `Pending = new Pending_(...)`.

## LPAD2105

**Error.** Two members of a smart enum have the same value. Only constants are compared.

**To fix it:** give each its own. A second name for a member is a computed property: `public static Size Default => Small;`.
