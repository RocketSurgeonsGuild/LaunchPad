# LaunchPadLoggingOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Hosting](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.hosting.md)
- Version: `2.0.1-pr.1767`
- Namespace: `Rocket.Surgery.LaunchPad.Hosting`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

RocketSerilogOptions.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Hosting;

public sealed class LaunchPadLoggingOptions
{
    // ...
}
```

## Constructors

- [LaunchPadLoggingOptions](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/constructors.md#constructor)

## Properties

- [ConsoleMessageTemplate](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#consolemessagetemplate) : `string` `get; set` -- The default console message template
- [DebugMessageTemplate](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#debugmessagetemplate) : `string` `get; set` -- The default debug message template
- [EnableConsoleLogging](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#enableconsolelogging) : `bool` `get; set` -- Enable or disable console logging, defaults to enabled
- [EnableDebugLogging](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#enabledebuglogging) : `bool` `get; set` -- Enable or disable debug logging, defaults to enabled
- [EnableTraceLogging](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#enabletracelogging) : `bool` `get; set` -- Enable or disable debug logging, defaults to enabled
- [TraceMessageTemplate](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#tracemessagetemplate) : `string` `get; set` -- The default debug message template
