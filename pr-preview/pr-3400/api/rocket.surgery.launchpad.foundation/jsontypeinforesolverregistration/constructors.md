# JsonTypeInfoResolverRegistration Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3400/api/rocket.surgery.launchpad.foundation.md)
- Type: [JsonTypeInfoResolverRegistration](/LaunchPad/pr-preview/pr-3400/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration.md)
- Kind: `Constructors`
- Members: `1`

A JSON type info resolver, usually a source generated `Serialization.JsonSerializerContext`, that the `SystemTextJsonJoint` puts in the `JsonSerializerOptions.TypeInfoResolverChain` of every `Json.JsonSerializerOptions` built from the service provider, and through them of the ASP.NET Core HTTP and MVC JSON options.

<a id="constructor"></a>
<a id="constructor-ijsontypeinforesolver-int"></a>

## JsonTypeInfoResolverRegistration(IJsonTypeInfoResolver, int)

- Name: `Constructor(IJsonTypeInfoResolver, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3400-merge.Sha.c89f6da90b1d57eb362293f5e254fd8f76078a91/src/Foundation/JsonTypeInfoResolverRegistration.cs#L19)

A JSON type info resolver, usually a source generated `Serialization.JsonSerializerContext`, that the `SystemTextJsonJoint` puts in the `JsonSerializerOptions.TypeInfoResolverChain` of every `Json.JsonSerializerOptions` built from the service provider, and through them of the ASP.NET Core HTTP and MVC JSON options.

```csharp
public record JsonTypeInfoResolverRegistration
{
    public JsonTypeInfoResolverRegistration(
        IJsonTypeInfoResolver Resolver,
        int Order = 0)
    {
        // ...
    }
}
```

## Parameters

- `Resolver` (`IJsonTypeInfoResolver`)
  The resolver to chain.
- `Order` (`int`) `optional`
  Where the resolver goes in the chain: lower comes first. An application's own resolvers default to 0.

## Remarks

Register one with [LaunchPadJsonServiceCollectionExtensions.AddJsonTypeInfoResolver(IServiceCollection, IJsonTypeInfoResolver, int)](/LaunchPad/pr-preview/pr-3400/api/rocket.surgery.launchpad.foundation/launchpadjsonservicecollectionextensions/methods.md#addjsontypeinforesolver-iservicecollection-ijsontypeinforesolver-int). Resolvers are chained by [JsonTypeInfoResolverRegistration.Order](/LaunchPad/pr-preview/pr-3400/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/properties.md#order), lowest first, then in the order they were registered, so the first resolver that knows a type wins.
