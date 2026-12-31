# LaunchPadRequestLoggingOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3819-merge.Sha.afb8316bc93fd6de5ce1d5b6fa4e4163b7b2ce21/foundation/src/AspNetCore/LaunchPadRequestLoggingOptions.cs)

What LaunchPad's request logging ( `UseLaunchPadRequestLogging`) adds to the event of each request.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore;

public sealed class LaunchPadRequestLoggingOptions
{
    // ...
}
```

## Remarks

Optionary binds these options from the [LaunchPadRequestLoggingOptions.SectionName](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingoptions/fields.md#sectionname) configuration section without reflection, for example `LaunchPad__RequestLogging__IncludeQueryString=true`, and describes them in the application's `appsettings.schema.json`. The [SerilogRequestLoggingJoint](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.aspnetcore/serilogrequestloggingjoint.md) registers them. Code can change them with `services.Configure<LaunchPadRequestLoggingOptions>`.

## Constructors

- [LaunchPadRequestLoggingOptions](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingoptions/constructors.md#constructor)

## Properties

- [IncludeQueryString](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingoptions/properties.md#includequerystring) : `bool` `get; set` -- Whether the event has the whole query string, as its `QueryString` property. The default is `false`.

## Fields

- [SectionName](/LaunchPad/pr-preview/pr-3819/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingoptions/fields.md#sectionname) : `string` `static` -- The configuration section the options are bound from.
