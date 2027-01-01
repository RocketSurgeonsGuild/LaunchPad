# LaunchPadLoggingOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Hosting](/LaunchPad/api/rocket.surgery.launchpad.hosting.md)
- Version: `2.0.1-beta.749`
- Namespace: `Rocket.Surgery.LaunchPad.Hosting`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.920067257ee03ea23d62e7319e0ebbb3a8538da1/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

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

- [LaunchPadLoggingOptions](/LaunchPad/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/constructors.md#constructor)

## Properties

- [ConsoleMessageTemplate](/LaunchPad/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#consolemessagetemplate) : `string` `get; set` -- The default console message template
- [DebugMessageTemplate](/LaunchPad/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#debugmessagetemplate) : `string` `get; set` -- The default debug message template
- [EnableConsoleLogging](/LaunchPad/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#enableconsolelogging) : `bool` `get; set` -- Enable or disable console logging, defaults to enabled
- [EnableDebugLogging](/LaunchPad/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#enabledebuglogging) : `bool` `get; set` -- Enable or disable debug logging, defaults to enabled
- [EnableTraceLogging](/LaunchPad/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#enabletracelogging) : `bool` `get; set` -- Enable or disable debug logging, defaults to enabled
- [IncludeActivityBaggage](/LaunchPad/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#includeactivitybaggage) : `bool` `get; set` -- Whether the events have the baggage of the current activity, as their properties. The default is `false`: baggage comes with a request, from whoever sent it, and can hold what doesn't belong in a log.
- [TraceMessageTemplate](/LaunchPad/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#tracemessagetemplate) : `string` `get; set` -- The default debug message template
