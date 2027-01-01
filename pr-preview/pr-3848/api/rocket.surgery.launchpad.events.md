# Rocket.Surgery.LaunchPad.Events

- Package: `Rocket.Surgery.LaunchPad.Events`
- Version: `2.0.1-pr.1598`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events)
- NuGet: [Rocket.Surgery.LaunchPad.Events](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events)

## Namespaces

### Rocket.Surgery.LaunchPad.Events

- [EventDeprecation](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventdeprecation.md) -- `record` `sealed` -- Says that an event is deprecated: its type is `[Obsolete]`, and may have a `Foundation.DeprecatedAttribute` with its dates.
- [EventDirection](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventdirection.md) -- `enum` -- Which way an event goes, as the application that lists it sees it.
- [EventHostMetadata](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventhostmetadata.md) -- `class` `sealed` -- What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.
- [EventHostServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions.md) -- `class` `static` -- Registers what an application's event hosts say of themselves.
- [EventListing](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventlisting.md) -- `record` `sealed` -- An event as one event host lists it.
- [EventsInstrumentation](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventsinstrumentation.md) -- `class` `static` -- The traces and metrics of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that ( `SendingInstrumentation`), and so does each delivery to an application that handles it ( `ReceivingInstrumentation`). Nothing is recorded or measured until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.
