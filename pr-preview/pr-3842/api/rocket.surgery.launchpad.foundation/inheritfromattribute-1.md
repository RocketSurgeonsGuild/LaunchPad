# InheritFromAttribute<T>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1581`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/foundation/src/Foundation/InheritFromAttribute.cs)
- Inherits: `Attribute`

Copies the members of another class, record, struct or interface onto this partial class or record, and writes a `With` method that takes their values from one.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed class InheritFromAttribute<T>
    : System.Attribute
    where T : notnull
{
    // ...
}
```

## Type Parameters

- `T` -- The type to copy from.

## Remarks

A type of the same project is copied as it is written: properties, fields, events and methods, with their comments and initial values. Constructors, operators and nested types are not copied, nor are the properties a positional record declares by its parameters. Of a type from another assembly the public properties and fields that can be set are copied; LPAD0002 names the public members that are not.

`With` sets what the other type has, its base classes included, and this type can set. A record changes a copy of itself. A class makes a new one and keeps its own values, so an abstract class, or one without a constructor that can be called without arguments, has no `With`.

## Constructors

- [InheritFromAttribute](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.foundation/inheritfromattribute-1/constructors.md#constructor) -- Copies the members of `T`.

## Properties

- [Exclude](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.foundation/inheritfromattribute-1/properties.md#exclude) : `string[]` `get; init` -- The names of the members to leave out, of the copy and of `With`.
