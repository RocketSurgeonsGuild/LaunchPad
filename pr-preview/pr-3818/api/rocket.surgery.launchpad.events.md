# Rocket.Surgery.LaunchPad.Events

- Package: `Rocket.Surgery.LaunchPad.Events`
- Version: `2.0.1-pr.1553`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3818-merge.Sha.e92107d22bc8fb6a88a2999e2f08307e3cbc9db0/eventing/src/Events)
- NuGet: [Rocket.Surgery.LaunchPad.Events](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events)

## Namespaces

### Rocket.Surgery.LaunchPad.Events

- [DocumentBuild](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/documentbuild.md) -- `class` `static` -- Tells a build that runs the application to write its OpenAPI and AsyncAPI documents ( `Microsoft.Extensions.ApiDescription.Server`) from the application itself.
- [EventDeprecation](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/eventdeprecation.md) -- `record` `sealed` -- Says that an event is deprecated: its type is `[Obsolete]`, and may have a `Foundation.DeprecatedAttribute` with its dates.
- [EventDirection](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/eventdirection.md) -- `enum` -- Which way an event goes, as the application that lists it sees it.
- [EventHostMetadata](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/eventhostmetadata.md) -- `class` `sealed` -- What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.
- [EventHostServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions.md) -- `class` `static` -- Registers what an application's event hosts say of themselves.
- [EventListing](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/eventlisting.md) -- `record` `sealed` -- An event as one event host lists it.
- [EventsInstrumentation](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/eventsinstrumentation.md) -- `class` `static` -- The traces and metrics of events. Publishing one is a span of the trace it is published in, such as an HTTP request's, each event host that sends it adds a span below that ( `SendingInstrumentation`), and so does each delivery to an application that handles it ( `ReceivingInstrumentation`). Nothing is recorded or measured until a listener subscribes to [EventsInstrumentation.Name](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/eventsinstrumentation/fields.md#name), which `LaunchPadEventsInstrumentationJoint` does in an application with OpenTelemetry.
- [IInboxCleaner](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/iinboxcleaner.md) -- `interface` -- Deletes from one inbox the events that were handled longer ago than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#retention). LaunchPad registers one for each inbox, which the background service calls unless [InboxOptions.CleanInBackground](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#cleaninbackground) is off.
- [InboxMessage](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/inboxmessage.md) -- `class` `sealed` -- An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is older than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#retention).
- [InboxOptions](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events/inboxoptions.md) -- `class` `sealed` -- How the inboxes of an application record the events they handle, and for how long.
