---
title: Event diagnostics
description: What LPAD4001 to LPAD4041 mean, which are about event hosts and the events they list.
---

These are about [event hosts](../../concepts/events/) and the events they list. Turning an error off doesn't repair what it is about: an event that can't be sent
or received is left out of the generated host, and a host that can't be generated isn't. Two hosts with one route or one topic (LPAD4008,
LPAD4033) are both generated, and clash when the application runs.

## LPAD4001

**Error.** An event host is no top-level static partial class, or it has type parameters.

**To fix it:** declare it `public static partial class`, at the top level and without type parameters. The code fix adds the modifiers.

## LPAD4002

**Error.** The project doesn't reference a package the host needs: that of its transport, which for Azure Service Bus is one to send and another to receive, or that of the outbox, which sending over Azure Service Bus needs too.

**To fix it:** add a `PackageReference` to the package the message names.

## LPAD4003

**Error.** A host lists an event twice, to send or to receive it. The first one counts.

**To fix it:** remove one of the two.

## LPAD4004

**Error.** The name of an event has other characters than letters, digits, `.`, `_` and `-`, or is `open` or `error`, which browsers use themselves.

**To fix it:** name it with `[Event(Name = "...")]` on its type.

## LPAD4005

**Error.** Two events of a host have the same name, so a client can't tell them apart.

**To fix it:** name one of them with `[Event(Name = "...")]` on its type.

## LPAD4006

**Error.** A listed type can't be an event, such as an array, a simple value or a type the host can't name.

**To fix it:** list a class, record, struct, union or interface of your own.

## LPAD4007

**Error.** The version of a listed event isn't a version.

**To fix it:** write a number (`2` or `2.1`) or a date (`2024-12-01`), with a status after it if you like (`2.1-beta`).

## LPAD4008

**Error.** Two hosts have the same route.

**To fix it:** give one of them another `Group` or `RoutePrefix`.

## LPAD4009

**Warning.** A host lists no event, or a class lists events without `[EventHost]`, so it does nothing.

**To fix it:** add what is missing, or remove the class.

## LPAD4010

**Error.** A host sets `AllowAnonymous` beside `Policy`, `Roles` or `AuthenticationSchemes`, which it would turn off, or beside an access rule.

**To fix it:** keep one of them.

## LPAD4011

**Error.** An attribute on the class of a host, or on one of its hooks, says who may connect, from where or how often, such as `[Authorize]` or
`[EnableCors]`. ASP.NET Core never sees that class, so nothing reads it.

**To fix it:** use the settings of `[EventHost]`, or say it in the hook the message names. See [who receives an event](../../concepts/events/#who-receives-an-event).

## LPAD4012

**Error.** A setting of a host or an event can't be read, or one that says who may connect is empty or blank. The generator can't see a constant that another source generator writes.

**To fix it:** write a literal, or a constant declared in your own code.

## LPAD4013

**Error.** A type marked `[Event]`, or a type it is nested in, is not `partial`. LaunchPad writes the type's `IEvent` into a part of its own.

**To fix it:** make the types the message names `partial`. The code fix does.

## LPAD4014

**Error.** An event host lists a type with `[Sends<T>]` that isn't marked `[Event]`, so it has no `IEvent` and can't be published. The host is generated without it. An event the host only receives needs no `[Event]`.

**To fix it:** mark the type `[Event]` and make it `partial`. For a type of a library you can't change, publish an event of your own that holds what it says.

## LPAD4020

**Error.** Two events of a SignalR host have names that differ only in case, which SignalR's clients ignore.

**To fix it:** name one of them with `[Event(Name = "...")]` on its type.

## LPAD4030

**Error.** A Service Bus host keeps what it sends in the outbox of a `DbContext`, names none, and the application has none or several.

**To fix it:** name the one your changes are saved with: `DbContext = typeof(...)`. An application without one needs a `DbContext` first.

## LPAD4031

**Error.** The type a host names as its `DbContext` isn't one the application can have.

**To fix it:** name a class derived from `DbContext` that isn't abstract and that the host can name.

## LPAD4032

**Error.** The name of an event can't be the name of a topic.

**To fix it:** give the event a name that starts and ends with a letter or a digit and has 260 characters at most.

## LPAD4033

**Error.** Two events have the same topic, whose name ignores case, or two Service Bus hosts send, or receive, one event.

**To fix it:** list the event on one host, and give each event a name of its own.

## LPAD4034

**Error.** A host has a setting its transport doesn't use, such as `Policy` over Service Bus.

**To fix it:** remove the setting.

## LPAD4036

**Error.** A host receives an event, and there is no request for its handler to take, or none that can be used.

**To fix it:** derive one: `public sealed record Message(Launched Event) : Received<Launched>(Event)`. The code fix does. See [receiving events](../../concepts/events/#receiving-events).

## LPAD4037

**Error.** Several requests are derived from the `Received<TEvent>` of one event, which is handed to one handler.

**To fix it:** keep one.

## LPAD4038

**Error.** A host receives events, and its `Subscription` is missing or can't be the name of one.

**To fix it:** name the application's subscription, with letters, digits, `.`, `_` and `-`, a letter or digit at each end, and 50 characters at most.

## LPAD4039

**Error.** A host lists an event to receive, and its transport only sends to clients.

**To fix it:** list it on a host over Azure Service Bus.

## LPAD4040

**Error.** A host that only receives records what it receives in the inbox of a `DbContext`, names none, and the application has none or several. One that sends as well gets [LPAD4030](#lpad4030).

**To fix it:** name the one the handlers save with, or set `Inbox = false` where every handler can safely run twice for one event. See [handled once](../../concepts/events/#handled-once).

## LPAD4041

**Error.** A host records what it receives in an inbox, and the project doesn't reference the package that has it.

**To fix it:** add a `PackageReference` to `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework`, or set `Inbox = false` as for [LPAD4040](#lpad4040).
