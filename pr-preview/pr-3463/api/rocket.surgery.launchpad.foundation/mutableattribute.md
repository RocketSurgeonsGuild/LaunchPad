# MutableAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1379`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3463-merge.Sha.e43178c13ecf4b2d814b8c5f295474d227c1a2ff/src/Foundation/MutableAttribute.cs)
- Inherits: `Attribute`

Makes the partial class it marks a mutable view model of another type: the generator gives the class a settable property for each of that type's properties, `From(value)` to copy a value into it, `ToImmutable()` to make the value from it and an implicit conversion each way. The copied type can be a class, a record, a record struct or a readonly record struct, in this assembly or another one. The class and the types that contain it must be partial.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed class MutableAttribute
    : System.Attribute
{
    // ...
}
```

## Remarks

A Blazor `EditForm` binds to the view model, which an immutable request can't be bound to. LaunchPad's validation writes the view model's validator, which validates the value it makes with that type's validator and one member at a time with that type's rules, so `LaunchPadValidator` applies the copied type's rules to the form. A property the class declares itself is not generated, and `From` and `ToImmutable()` use it.

## Constructors

- [MutableAttribute(Type)](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.foundation/mutableattribute/constructors.md#constructor-type) -- Makes the partial class it marks a mutable view model of another type: the generator gives the class a settable property for each of that type's properties, `From(value)` to copy a value into it, `ToImmutable()` to make the value from it and an implicit conversion each way. The copied type can be a class, a record, a record struct or a readonly record struct, in this assembly or another one. The class and the types that contain it must be partial.

## Properties

- [Type](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.foundation/mutableattribute/properties.md#type) : `Type` `get` -- The type the class is a mutable view model of.
