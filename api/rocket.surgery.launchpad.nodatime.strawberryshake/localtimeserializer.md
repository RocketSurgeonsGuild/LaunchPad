# LocalTimeSerializer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake](/LaunchPad/api/rocket.surgery.launchpad.nodatime.strawberryshake.md)
- Version: `2.0.1-beta.754`
- Namespace: `Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/hotchocolate/src/NodaTime.StrawberryShake/LocalTimeSerializer.cs)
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
