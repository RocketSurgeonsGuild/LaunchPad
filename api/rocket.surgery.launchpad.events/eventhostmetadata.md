# EventHostMetadata

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-beta.756`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.5c411190f96da11015781f9228e881f95e141928/eventing/src/Events/EventHostMetadata.cs)

What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.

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

- [EventHostMetadata(string, IReadOnlyList<EventListing>)](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/constructors.md#constructor-string-ireadonlylist-eventlisting) -- What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.

## Properties

- [AddressBindings](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#addressbindings) : `string?` `get; init` -- What only the transport knows about the endpoint, as the JSON of the document's `bindings`: `{"x-sse":{"method":"GET"}}`.
- [AddressBindingsFactory](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#addressbindingsfactory) : `Func<IServiceProvider, string>` `get; init` -- Makes the [EventHostMetadata.AddressBindings](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#addressbindings) from the services of the running application, for a transport whose clients have to know something the application decides, such as the protocols of a hub. It is used in place of [EventHostMetadata.AddressBindings](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#addressbindings).
- [AuthenticationSchemes](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#authenticationschemes) : `IReadOnlyList<string>` `get; init` -- The authentication schemes the endpoint of a host with [EventHostMetadata.RequiredScopes](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#requiredscopes) takes, or none where it takes the application's default ones. The documents use it too, and nothing is decided by it.
- [Description](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#description) : `string?` `get; init` -- What the host is for: the summary of its documentation.
- [Events](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#events) : [IReadOnlyList<EventListing>](/LaunchPad/api/rocket.surgery.launchpad.events/eventlisting.md) `get` -- The events the host lists, in the order it lists them.
- [FullName](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#fullname) : `string` `get; init` -- The name of the event host with its namespace, which no other host of the application has. An outbox keeps it with an event, so that what is in there is sent by the same host.
- [Name](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#name) : `string` `get` -- The name of the event host.
- [Protocol](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#protocol) : `string?` `get; init` -- The protocol a client speaks to get the host's events: `sse`, `wss`, `amqp`. A host without one is in no document.
- [RequiredScopes](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#requiredscopes) : `IReadOnlyList<IReadOnlyList<string>>` `get; init` -- What a client needs to connect: every scope of one of these sets. Where the only set is empty, the rules name no scope: a client has to be signed in, and may have to meet a policy. Null for a host that states no access rule. The documents publish it, and nothing is decided by it.
- [Route](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#route) : `string?` `get; init` -- The route of the endpoint the host's clients connect to, for a transport that has one. The documents state the route the endpoint is mapped to, which can have a prefix in front of this one, and leave out a host whose endpoint the application doesn't map. Null for a transport without an endpoint, whose events each have an [EventListing.Address](/LaunchPad/api/rocket.surgery.launchpad.events/eventlisting/properties.md#address).
- [Server](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#server) : `string?` `get; init` -- The server the host's events go through, when it isn't the application itself: a host name, in which `{name}` stands for what only a deployment knows ( `{namespace}.servicebus.windows.net`).

## Methods

- [Sends](/LaunchPad/api/rocket.surgery.launchpad.events/eventhostmetadata/methods.md#sends) : `bool` -- Whether the host sends an event, which its outbox and what pushes to its clients ask for each event that is published.
