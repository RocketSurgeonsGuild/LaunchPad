# LocalTimeSerializer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake](/LaunchPad/api/rocket.surgery.launchpad.nodatime.strawberryshake.md)
- Version: `2.0.1-beta.750`
- Namespace: `Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.10cd3e0e076174cf1247b11c0ac1b1ffbe417653/hotchocolate/src/NodaTime.StrawberryShake/LocalTimeSerializer.cs)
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
