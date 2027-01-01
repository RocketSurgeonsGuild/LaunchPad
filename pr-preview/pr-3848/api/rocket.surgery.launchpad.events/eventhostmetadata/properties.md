# EventHostMetadata Properties

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.md)
- Type: [EventHostMetadata](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventhostmetadata.md)
- Kind: `Properties`
- Members: `11`

What an event host sends, how, and where. The code LaunchPad's analyzer writes for the host registers it as a service ( [EventHostServiceCollectionExtensions.AddEventHost(IServiceCollection, EventHostMetadata)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventhostservicecollectionextensions/methods.md#addeventhost-iservicecollection-eventhostmetadata)), and the endpoint of a host that has one carries the same object as metadata.

<a id="addressbindings"></a>

## AddressBindings

- Name: `AddressBindings`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs)

What only the transport knows about the endpoint, as the JSON of the document's `bindings`: `{"x-sse":{"method":"GET"}}`.

```csharp
public string? AddressBindings { get; init; }
```

<a id="addressbindingsfactory"></a>

## AddressBindingsFactory

- Name: `AddressBindingsFactory`
- Modifiers: `nullable` `get; init`
- Returns: `Func<IServiceProvider, string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs)

Makes the [EventHostMetadata.AddressBindings](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#addressbindings) from the services of the running application, for a transport whose clients have to know something the application decides, such as the protocols of a hub. It is used in place of [EventHostMetadata.AddressBindings](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#addressbindings).

```csharp
public Func<IServiceProvider, string>? AddressBindingsFactory { get; init; }
```

<a id="authenticationschemes"></a>

## AuthenticationSchemes

- Name: `AuthenticationSchemes`
- Modifiers: `get; init`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs)

The authentication schemes the endpoint of a host with [EventHostMetadata.RequiredScopes](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventhostmetadata/properties.md#requiredscopes) takes, or none where it takes the application's default ones. The documents use it too, and nothing is decided by it.

```csharp
public IReadOnlyList<string> AuthenticationSchemes { get; init; }
```

<a id="description"></a>

## Description

- Name: `Description`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs)

What the host is for: the summary of its documentation.

```csharp
public string? Description { get; init; }
```

<a id="events"></a>

## Events

- Name: `Events`
- Modifiers: `get`
- Returns: [IReadOnlyList<EventListing>](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventlisting.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs#L31)

The events the host lists, in the order it lists them.

```csharp
public IReadOnlyList<EventListing> Events { get; }
```

<a id="fullname"></a>

## FullName

- Name: `FullName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs)

The name of the event host with its namespace, which no other host of the application has. An outbox keeps it with an event, so that what is in there is sent by the same host.

```csharp
public string FullName { get; init; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs#L20)

The name of the event host.

```csharp
public string Name { get; }
```

<a id="protocol"></a>

## Protocol

- Name: `Protocol`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs)

The protocol a client speaks to get the host's events: `sse`, `wss`, `amqp`. A host without one is in no document.

```csharp
public string? Protocol { get; init; }
```

<a id="requiredscopes"></a>

## RequiredScopes

- Name: `RequiredScopes`
- Modifiers: `nullable` `get; init`
- Returns: `IReadOnlyList<IReadOnlyList<string>>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs)

What a client needs to connect: every scope of one of these sets. Where the only set is empty, the rules name no scope: a client has to be signed in, and may have to meet a policy. Null for a host that states no access rule. The documents publish it, and nothing is decided by it.

```csharp
public IReadOnlyList<IReadOnlyList<string>>? RequiredScopes { get; init; }
```

<a id="route"></a>

## Route

- Name: `Route`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs)

The route of the endpoint the host's clients connect to, for a transport that has one. The documents state the route the endpoint is mapped to, which can have a prefix in front of this one, and leave out a host whose endpoint the application doesn't map. Null for a transport without an endpoint, whose events each have an [EventListing.Address](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events/eventlisting/properties.md#address).

```csharp
public string? Route { get; init; }
```

<a id="server"></a>

## Server

- Name: `Server`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events/EventHostMetadata.cs)

The server the host's events go through, when it isn't the application itself: a host name, in which `{name}` stands for what only a deployment knows ( `{namespace}.servicebus.windows.net`).

```csharp
public string? Server { get; init; }
```
