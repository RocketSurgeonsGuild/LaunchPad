# EventsInstrumentation Fields

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.md)
- Type: [EventsInstrumentation](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events/eventsinstrumentation.md)
- Kind: `Fields`
- Members: `3`

The traces and metrics of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that ( `SendingInstrumentation`), and so does each delivery to an application that handles it ( `ReceivingInstrumentation`). Nothing is recorded or measured until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.

<a id="eventhosttag"></a>

## EventHostTag

- Name: `EventHostTag`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/eventing/src/Events/EventsInstrumentation.cs)

The name of the tag that says which event host a measurement is about: its full name.

```csharp
public const static string EventHostTag
```

<a id="eventnametag"></a>

## EventNameTag

- Name: `EventNameTag`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/eventing/src/Events/EventsInstrumentation.cs)

The name of the tag that says which event a measurement is about: its name on the wire.

```csharp
public const static string EventNameTag
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/eventing/src/Events/EventsInstrumentation.cs)

The name of the activity source and of the meters.

```csharp
public const static string Name
```
