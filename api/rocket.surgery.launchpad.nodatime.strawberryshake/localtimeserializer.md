# LocalTimeSerializer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake](/LaunchPad/api/rocket.surgery.launchpad.nodatime.strawberryshake.md)
- Version: `2.0.1-beta.755`
- Namespace: `Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/hotchocolate/src/NodaTime.StrawberryShake/LocalTimeSerializer.cs)
- Inherits: `NodaTimeStringScalarSerializer<LocalTime>`

General purpose LocalTime Serializer

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake;

public sealed class LocalTimeSerializer
    : Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake.NodaTimeStringScalarSerializer<NodaTime.LocalTime>
{
    // ...
}
```

## Constructors

- [LocalTimeSerializer](/LaunchPad/api/rocket.surgery.launchpad.nodatime.strawberryshake/localtimeserializer/constructors.md#constructor) -- Create a new LocalTimeSerializer
