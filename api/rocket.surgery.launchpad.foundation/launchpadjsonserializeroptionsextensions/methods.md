# LaunchPadJsonSerializerOptionsExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [LaunchPadJsonSerializerOptionsExtensions](/LaunchPad/api/rocket.surgery.launchpad.foundation/launchpadjsonserializeroptionsextensions.md)
- Kind: `Methods`
- Members: `1`

Builds the `JsonSerializerOptions.TypeInfoResolverChain` of a `Json.JsonSerializerOptions` from registered resolvers.

<a id="addtypeinforesolvers"></a>
<a id="addtypeinforesolvers-jsonserializeroptions-ienumerable-jsontypeinforesolverregistration"></a>

## AddTypeInfoResolvers(JsonSerializerOptions, IEnumerable<JsonTypeInfoResolverRegistration>)

- Name: `AddTypeInfoResolvers(JsonSerializerOptions, IEnumerable<JsonTypeInfoResolverRegistration>)`
- Modifiers: `extension`
- Returns: `JsonSerializerOptions`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.463e46d07500b9bdbdd83d7e5487d387306b94fe/foundation/src/Foundation/LaunchPadJsonSerializerOptionsExtensions.cs#L25-L42)

Puts the resolvers in front of the options' `JsonSerializerOptions.TypeInfoResolverChain`, ordered by [JsonTypeInfoResolverRegistration.Order](/LaunchPad/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration/properties.md#order).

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
- `registrations` ([IEnumerable<JsonTypeInfoResolverRegistration>](/LaunchPad/api/rocket.surgery.launchpad.foundation/jsontypeinforesolverregistration.md))
  The registered resolvers.

## Returns

`JsonSerializerOptions` -- The options.

## Remarks

LaunchPad never adds the reflection based resolver: a type no registered JSON context knows fails the same way in a JIT application as in a native AOT one. A reflection resolver the application put in the chain itself stays where it is. Resolvers already in the chain are not added again.
