# LaunchPadJsonSerializerOptionsExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.foundation.md)
- Type: [LaunchPadJsonSerializerOptionsExtensions](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.foundation/launchpadjsonserializeroptionsextensions.md)
- Kind: `Methods`
- Members: `1`

Builds the `JsonSerializerOptions.TypeInfoResolverChain` of a `Json.JsonSerializerOptions` from registered resolvers.

<a id="addtypeinforesolvers"></a>
<a id="addtypeinforesolvers-jsonserializeroptions-ienumerable-jsontypeinforesolverregistration"></a>

## AddTypeInfoResolvers(JsonSerializerOptions, IEnumerable<JsonTypeInfoResolverRegistration>)

- Name: `AddTypeInfoResolvers(JsonSerializerOptions, IEnumerable<JsonTypeInfoResolverRegistration>)`
- Modifiers: `extension`
- Returns: `JsonSerializerOptions`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3605-merge.Sha.c57c802077fb94a0b9fcc09a8f5fb0a2b0619a45/src/Foundation/LaunchPadJsonSerializerOptionsExtensions.cs#L25-L42)

Puts the resolvers in front of the options' `JsonSerializerOptions.TypeInfoResolverChain`, ordered by [JsonTypeInfoResolverRegistration.Order](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/properties.md#order).

```csharp
public static class LaunchPadJsonSerializerOptionsExtensions
{
    public static JsonSerializerOptions AddTypeInfoResolvers(
        this JsonSerializerOptions options,
        IEnumerable<JsonTypeInfoResolverRegistration> registrations)
    {
        // ...
    }
}
```

## Parameters

- `options` (`JsonSerializerOptions`)
  The options to configure.
- `registrations` ([IEnumerable<JsonTypeInfoResolverRegistration>](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration.md))
  The registered resolvers.

## Returns

`JsonSerializerOptions` -- The options.

## Remarks

LaunchPad never adds the reflection based resolver: a type no registered JSON context knows fails the same way in a JIT application as in a native AOT one. A reflection resolver the application put in the chain itself stays where it is. Resolvers already in the chain are not added again.
