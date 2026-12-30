# EventHostMetadata

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1683`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/eventing/src/Foundation.Events/EventHostMetadata.cs)

What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class EventHostMetadata
{
    // ...
}
```

## Remarks

It is what the AsyncAPI documents are written from, and it names nothing of theirs: a transport describes itself with it, so that the package that writes the documents knows no transport. Every JSON text in it is an object.

## Constructors

- [EventHostMetadata(string, IReadOnlyList<EventListing>)](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/constructors.md#constructor-string-ireadonlylist-eventlisting) -- What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.

## Properties

- [AddressBindings](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#addressbindings) : `string?` `get; init` -- What only the transport knows about the endpoint, as the JSON of the document's `bindings`: `{"x-sse":{"method":"GET"}}`.
- [AddressBindingsFactory](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#addressbindingsfactory) : `Func<IServiceProvider, string>` `get; init` -- Makes the [EventHostMetadata.AddressBindings](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#addressbindings) from the services of the running application, for a transport whose clients have to know something the application decides, such as the protocols of a hub. It is used in place of [EventHostMetadata.AddressBindings](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#addressbindings).
- [Description](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#description) : `string?` `get; init` -- What the host is for: the summary of its documentation.
- [Events](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#events) : [IReadOnlyList<EventListing>](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventlisting.md) `get` -- The events the host lists, in the order it lists them.
- [Name](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#name) : `string` `get` -- The name of the event host.
- [Protocol](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#protocol) : `string?` `get; init` -- The protocol a client speaks to get the host's events: `sse`, `wss`, `amqp`. A host without one is in no document.
- [Route](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#route) : `string?` `get; init` -- The route of the endpoint the host's clients connect to, for a transport that has one. The documents state the route the endpoint is mapped to, which can have a prefix in front of this one, and leave out a host whose endpoint the application doesn't map. Null for a transport without an endpoint, whose events each have an [EventListing.Address](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#address).
- [Server](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#server) : `string?` `get; init` -- The server the host's events go through, when it isn't the application itself: a host name, in which `{name}` stands for what only a deployment knows ( `{namespace}.servicebus.windows.net`).
