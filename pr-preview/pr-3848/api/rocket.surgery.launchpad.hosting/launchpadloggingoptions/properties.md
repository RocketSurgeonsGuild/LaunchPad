# LaunchPadLoggingOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Hosting](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.hosting.md)
- Type: [LaunchPadLoggingOptions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.hosting/launchpadloggingoptions.md)
- Kind: `Properties`
- Members: `7`

RocketSerilogOptions.

<a id="consolemessagetemplate"></a>

## ConsoleMessageTemplate

- Name: `ConsoleMessageTemplate`
- Modifiers: `get; set`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

The default console message template

```csharp
public string ConsoleMessageTemplate { get; set; }
```

<a id="debugmessagetemplate"></a>

## DebugMessageTemplate

- Name: `DebugMessageTemplate`
- Modifiers: `get; set`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

The default debug message template

```csharp
public string DebugMessageTemplate { get; set; }
```

<a id="enableconsolelogging"></a>

## EnableConsoleLogging

- Name: `EnableConsoleLogging`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

Enable or disable console logging, defaults to enabled

```csharp
public bool EnableConsoleLogging { get; set; }
```

<a id="enabledebuglogging"></a>

## EnableDebugLogging

- Name: `EnableDebugLogging`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

Enable or disable debug logging, defaults to enabled

```csharp
public bool EnableDebugLogging { get; set; }
```

<a id="enabletracelogging"></a>

## EnableTraceLogging

- Name: `EnableTraceLogging`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

Enable or disable debug logging, defaults to enabled

```csharp
public bool EnableTraceLogging { get; set; }
```

<a id="includeactivitybaggage"></a>

## IncludeActivityBaggage

- Name: `IncludeActivityBaggage`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

Whether the events have the baggage of the current activity, as their properties. The default is `false`: baggage comes with a request, from whoever sent it, and can hold what doesn't belong in a log.

```csharp
public bool IncludeActivityBaggage { get; set; }
```

<a id="tracemessagetemplate"></a>

## TraceMessageTemplate

- Name: `TraceMessageTemplate`
- Modifiers: `get; set`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Hosting/LaunchPadLoggingOptions.cs)

The default debug message template

```csharp
public string TraceMessageTemplate { get; set; }
```
