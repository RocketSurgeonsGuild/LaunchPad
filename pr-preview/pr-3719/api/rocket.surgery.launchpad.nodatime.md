# Rocket.Surgery.LaunchPad.NodaTime

- Package: `Rocket.Surgery.LaunchPad.NodaTime`
- Version: `2.0.1-pr.1717`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/foundation/src/NodaTime)
- NuGet: [Rocket.Surgery.LaunchPad.NodaTime](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.NodaTime)

## Namespaces

### Rocket.Surgery.LaunchPad.NodaTime

- [InstantDateTimeOffsetPattern](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.nodatime/instantdatetimeoffsetpattern.md) -- `class` `sealed` -- A pattern used to create an instant from a serialized DateTimeOffset value
- [NodaTimeLoggerConfigurationExtensions](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.nodatime/nodatimeloggerconfigurationextensions.md) -- `class` `static` -- Adds the Destructure.NodaTimeTypes() extension to `LoggerConfiguration`.
- [NodaTimeOptions](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.nodatime/nodatimeoptions.md) -- `class` `sealed` -- The options of the NodaTime support, set on the joint context to change how it behaves.
- [NodaTimeSystemTextJsonSerializationExtensions](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.nodatime/nodatimesystemtextjsonserializationextensions.md) -- `class` `static` -- Extensions for noda time
- [SystemTextJsonCompositeNodaPatternConverter<T>](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.nodatime/systemtextjsoncompositenodapatternconverter-1.md) -- `class` `sealed` -- A JSON converter for types which can be represented by a single string value, parsed or formatted from an `Text.IPattern`1`.

### Rocket.Surgery.LaunchPad.NodaTime.Joints

- [NodaTimeSerilogJoint](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.nodatime/nodatimeserilogjoint.md) -- `class` `sealed` -- A joint that destructures the NodaTime types in the logger Dovetail creates, the way [NodaTimeLoggerConfigurationExtensions.NodaTimeTypes(LoggerDestructuringConfiguration)](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.nodatime/nodatimeloggerconfigurationextensions/methods.md#nodatimetypes-loggerdestructuringconfiguration) does. Implements the `Joints.ISerilogJoint`
- [NodaTimeSystemTextJsonJoint](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.nodatime/nodatimesystemtextjsonjoint.md) -- `class` `sealed` -- A joint that configures `Json.JsonSerializerOptions` with the NodaTime converters, using the `IDateTimeZoneProvider` that is registered. Implements the `Joints.IServiceJoint`
- [TimeJoint](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.nodatime/timejoint.md) -- `class` `sealed` -- A joint that registers the clock, time provider and time zone provider. Implements the `Joints.IServiceJoint`
