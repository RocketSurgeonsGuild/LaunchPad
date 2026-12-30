---
title: Copied and tracked members
description: What LPAD0001 to LPAD0009 mean, which are about InheritFrom, Mutable and property tracking.
---

The generators that write members into your types report these: `[InheritFrom]`, `[Mutable]`, `IPropertyTracking<T>` and
`IOptionalTracking<T>`.

## LPAD0001

**Error.** A generator has members to write into a type, and the type or one that contains it isn't `partial`. The message names the one
to change. Nothing is written for the type.

**To fix it:** add `partial` to the type the message names.

## LPAD0002

**Warning.** `[InheritFrom]` can't copy a member from a type in another assembly. Only the members a reference shows can be copied: public
properties with a `set` or `init` accessor, and public fields that aren't read only. The other members are copied.

**To fix it:** declare the member yourself, or leave it out with `Exclude`. In a type of the same project every member is copied.

## LPAD0005

**Error.** A type that tracks the changes of another one is a class where that one is a record, or a record where it is a class. Nothing is
written for it.

**To fix it:** declare it as the message says. The input of an `IOptionalTracking<T>` can be either where `T` is a struct.

## LPAD0009

**Error.** `[InheritFrom]` names a type that has nothing to copy, such as an enum, a delegate or `typeof(Page<>)`.

**To fix it:** name a class, a record, a struct or an interface, and give a generic type its type arguments: `typeof(Page<Rocket>)`.
