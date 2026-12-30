# DomainPrimitiveDescription<TPrimitive, TValue>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Primitives](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.primitives.md)
- Version: `2.0.1-pr.1489`
- Namespace: `Rocket.Surgery.LaunchPad.Primitives.Descriptions`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3615-merge.Sha.d1d8f79b1862bf92b243ecbd7eeb8723ee36b1a4/src/Primitives/Descriptions/DomainPrimitiveDescription.cs)
- Inherits: [DomainPrimitiveDescription](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.primitives/domainprimitivedescription.md)

The description of one domain primitive, which knows the domain primitive and its value as generic arguments.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Primitives.Descriptions;

public sealed class DomainPrimitiveDescription<TPrimitive, TValue>
    : Rocket.Surgery.LaunchPad.Primitives.Descriptions.DomainPrimitiveDescription
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>
    where TValue : notnull
{
    // ...
}
```

## Type Parameters

- `TPrimitive` -- The domain primitive.
- `TValue` -- Its value.

## Constructors

- [DomainPrimitiveDescription](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.primitives/domainprimitivedescription-2/constructors.md#constructor) -- Creates the description; the Primitives generator writes one for every domain primitive.

## Properties

- [Type](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.primitives/domainprimitivedescription-2/properties.md#type) : `Type` `get` -- The domain primitive.
- [ValueType](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.primitives/domainprimitivedescription-2/properties.md#valuetype) : `Type` `get` -- The value the domain primitive holds, which is what it is written as.

## Methods

- [Accept(IDomainPrimitiveVisitor<TResult>)](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.primitives/domainprimitivedescription-2/methods.md#accept-idomainprimitivevisitor-tresult) : `TResult` -- Hands the domain primitive and its value to `visitor` as generic arguments.
