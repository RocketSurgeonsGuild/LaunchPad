# JsonTypeInfoResolverRegistration

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1696`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.e5783604320422aeda43c28a134365191ac04a5b/foundation/src/Foundation/JsonTypeInfoResolverRegistration.cs)
- Implements: `IEquatable<JsonTypeInfoResolverRegistration>`

A JSON type info resolver, usually a source generated `Serialization.JsonSerializerContext`, that the `SystemTextJsonJoint` puts in the `JsonSerializerOptions.TypeInfoResolverChain` of every `Json.JsonSerializerOptions` built from the service provider, and through them of the ASP.NET Core HTTP and MVC JSON options.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed record JsonTypeInfoResolverRegistration
    : System.IEquatable<Rocket.Surgery.LaunchPad.Foundation.JsonTypeInfoResolverRegistration>
{
    // ...
}
```

## Remarks

Register one with [LaunchPadJsonServiceCollectionExtensions.AddJsonTypeInfoResolver(IServiceCollection, IJsonTypeInfoResolver, int)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/launchpadjsonservicecollectionextensions/methods.md#addjsontypeinforesolver-iservicecollection-ijsontypeinforesolver-int). Resolvers are chained by [JsonTypeInfoResolverRegistration.Order](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/properties.md#order), lowest first, then in the order they were registered, so the first resolver that knows a type wins.

## Constructors

- [JsonTypeInfoResolverRegistration(IJsonTypeInfoResolver, int)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/constructors.md#constructor-ijsontypeinforesolver-int) -- A JSON type info resolver, usually a source generated `Serialization.JsonSerializerContext`, that the `SystemTextJsonJoint` puts in the `JsonSerializerOptions.TypeInfoResolverChain` of every `Json.JsonSerializerOptions` built from the service provider, and through them of the ASP.NET Core HTTP and MVC JSON options.

## Properties

- [Order](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/properties.md#order) : `int` `get; init` -- Where the resolver goes in the chain: lower comes first. An application's own resolvers default to 0.
- [Resolver](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/properties.md#resolver) : `IJsonTypeInfoResolver` `get; init` -- The resolver to chain.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/methods.md#clone) : [JsonTypeInfoResolverRegistration](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration.md)
- [Deconstruct(IJsonTypeInfoResolver, int)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/methods.md#deconstruct-ijsontypeinforesolver-int)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(JsonTypeInfoResolverRegistration?)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/methods.md#equals-jsontypeinforesolverregistration) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(JsonTypeInfoResolverRegistration?, JsonTypeInfoResolverRegistration?)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/methods.md#op-equality-jsontypeinforesolverregistration-jsontypeinforesolverregistration) : `bool` `static`
- [op_Inequality(JsonTypeInfoResolverRegistration?, JsonTypeInfoResolverRegistration?)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/methods.md#op-inequality-jsontypeinforesolverregistration-jsontypeinforesolverregistration) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/methods.md#tostring) : `string` -- Returns a string that represents the current object.

## Fields

- [LibraryOrder](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/fields.md#libraryorder) : `int` `static` -- The order LaunchPad's own resolvers are registered with, behind the application's, so an application can take over any type.
