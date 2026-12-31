# LaunchPadLoggingOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Hosting](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.hosting.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Hosting`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3739-merge.Sha.2d9914cb04bc5347d2b404316af5b036d6bf3b44/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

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

- [LaunchPadLoggingOptions](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/constructors.md#constructor)

## Properties

- [ConsoleMessageTemplate](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#consolemessagetemplate) : `string` `get; set` -- The default console message template
- [DebugMessageTemplate](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#debugmessagetemplate) : `string` `get; set` -- The default debug message template
- [EnableConsoleLogging](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#enableconsolelogging) : `bool` `get; set` -- Enable or disable console logging, defaults to enabled
- [EnableDebugLogging](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#enabledebuglogging) : `bool` `get; set` -- Enable or disable debug logging, defaults to enabled
- [EnableTraceLogging](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#enabletracelogging) : `bool` `get; set` -- Enable or disable debug logging, defaults to enabled
- [IncludeActivityBaggage](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#includeactivitybaggage) : `bool` `get; set` -- Whether the events have the baggage of the current activity, as their properties. The default is `false`: baggage comes with a request, from whoever sent it, and can hold what doesn't belong in a log.
- [TraceMessageTemplate](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions/properties.md#tracemessagetemplate) : `string` `get; set` -- The default debug message template
