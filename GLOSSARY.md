# LaunchPad

A simple starting point for building .NET applications. It assembles Specular (assembly scanning) and Dovetail (build-time composition) into ready-to-use wiring for common application types and libraries.

## Language

**Joint**:
A unit of application wiring that Dovetail resolves and applies at build time. LaunchPad's replacement for what it previously called a convention.
_Avoid_: Convention, module

**Host model**:
The kind of application a project is (generic host, ASP.NET Core, Blazor WebAssembly, MAUI or Uno), decided at build time from its SDK and referenced assemblies. It determines which joints apply.
_Avoid_: Environment, host type

**Integration package**:
A package that adds LaunchPad support for one third-party technology on one surface, for example NodaTime with HotChocolate, or LaunchPad's validation with ASP.NET Core. One technology usually has several.
_Avoid_: Plugin, add-on, extension

**Direct reference**:
A package or project reference a project declares itself, as opposed to one it only receives transitively. LaunchPad's templates and SDK detection act only on direct references.
_Avoid_: Direct dependency

**Template**:
Source shipped inside a package and written into a consuming project only when its host model and referenced libraries match, so unused wiring never compiles in.
_Avoid_: Snippet, scaffold

**Area**:
A part of the repository with a folder of its own, which holds its packages (`src`) and their tests (`test`): foundation, eventing, grpc, hotchocolate, openapi, sdk and, with its applications beside `test`, sample. An area may build on foundation, and foundation on no other. An application never sees areas.
_Avoid_: Module, layer

**Operation**:
A mediator request, with its response, that is exposed over one or more transports. It is the same thing whether it is reached as an HTTP endpoint, a gRPC method or a GraphQL field.
_Avoid_: Endpoint, contract, action

**Patch operation**:
An operation whose request carries only the changes to another operation's request. It completes by applying those changes to the current request and sending that operation, which validates the result.
_Avoid_: Partial update, patch request

**Contracts project**:
The project that holds operations and their response types, shared by the servers that expose them.
_Avoid_: Shared project, API project

**Transport**:
A way of carrying an operation between a client and a server (Minimal API, MVC controllers, gRPC or GraphQL), or an event from an application to other applications or to its clients (Azure Service Bus, server-sent events, SignalR).
_Avoid_: Protocol, channel

**Operation host**:
A server type that declares, one by one, the operations it exposes over one transport. An operation is only reachable where a host declares it.
_Avoid_: Marker, mapper, endpoint group, API surface

**Event host**:
A type that declares, one by one, the events an application sends and receives over one transport. An event only leaves or enters the application where an event host declares it.
_Avoid_: Publisher, consumer, subscriber, bus

**Producer** and **consumer**:
The two sides of an event: a producer sends it, a consumer receives and handles it. One application can be both. A package whose name has `Events.Producers` is only for sending, one with `Events.Consumers` only for receiving, and one with neither serves both sides.
_Avoid_: Using either for an event host, which can list events of both sides

**Group**:
The name an operation host gives its operations: the middle of their routes, the gRPC package and service.
_Avoid_: Area, module, route prefix

**Event**:
A message that says something happened, declared as part of an application's contract and sent to other processes without any of them asking for it. An application can send events, receive those of others, or both.
_Avoid_: Notification (that is the mediator's, and never leaves the process), integration event, message (that is anything a transport carries)

**Audience**:
Who an operation or event is for: private (the application's own front end, changed together with it), internal (other teams of the same organization) or public (partners and customers). It says how freely the operation or event can change.
_Avoid_: Visibility, scope, API group, document name

**Union response**:
An operation's response that is one of a fixed set of cases, one value case and any number of error cases, so the handler reports an error by returning it instead of throwing.
_Avoid_: Union result, result type, OneOf, discriminated result

**Value case**:
The case of a union response that answers as the operation's successful response.
_Avoid_: Success case, ok case

**Error case**:
A case of a union response that answers as an error on every transport, carrying its case name and its own status.
_Avoid_: Failure, error result, fault

**Mediator**:
The library that dispatches an application's operations: Keryx. LaunchPad's packages do not depend on it; the generated servers and the templates use it in the application.
_Avoid_: MediatR (as a generic term), bus, dispatcher, mediator profile (LaunchPad supports one mediator)

**LaunchPad SDK**:
The MSBuild SDK an application opts into so that the right LaunchPad packages are chosen from what the project references. It builds on Dovetail's SDK. `Rocket.Surgery.LaunchPad.Sdk` chains `Joinery.Dovetail.Sdk`; `Rocket.Surgery.LaunchPad.Sdk.Console`, for command line applications on ConsoleAppFramework, chains `Joinery.Dovetail.Sdk.Console`; `Rocket.Surgery.LaunchPad.Sdk.Web` and the other mirrors of the Microsoft SDKs (Worker, Razor, BlazorWebAssembly, WebAssembly, WindowsDesktop) each take the place of the Microsoft SDK of the same name and chain Dovetail's mirror of it.
_Avoid_: Meta-package, bundle

**Union case**:
One of the types a union response can hold: its value case or one of its error cases.
_Avoid_: Variant, arm, branch

**Native union**:
A union declared with the C# language's own union syntax, `union X(A, B);`. Every LaunchPad union is one, or a hand-written custom union of the same shape.
_Avoid_: Built-in union, portable union (the `[Union] partial struct` form LaunchPad had before it targeted .NET 11 only), generated union, polyfilled union

**Problem**:
One of LaunchPad's standard error cases (not found, invalid, unprocessable, unauthorized, forbidden, conflict, precondition failed), which carries the details every transport writes into its error shape.
_Avoid_: Error result, failure, problem details (that is the HTTP shape of a problem)

**Entity tag**:
An opaque value that identifies one state of what a response describes. A caller sends back the entity tag it read, so a change is made only if nothing changed in between.
_Avoid_: Version, row version, concurrency token (those are what an application makes an entity tag from), ETag (that is the HTTP header an entity tag travels in)

**JSON context**:
The JSON metadata an application or package hands to LaunchPad, prepared at build time, so its types are read and written without reflection. LaunchPad uses only the JSON contexts it is given.
_Avoid_: Serializer context, type resolver, JSON options

**JSON context manifest**:
The list of its types an assembly declares as crossing the wire as JSON, from which the applications that reference it get their JSON context.
_Avoid_: JSON registry, type list

**Access rule**:
What a request states about who may send it: a caller with a scope, one who passes a policy, or anyone who is signed in. It looks at the caller, never at the data the request is about. The mediator refuses a request that states none.
_Avoid_: Rule on its own (that is a domain primitive's or a validator's), permission, guard, requirement (that is ASP.NET Core's type)

**Scope**:
A named right in a caller's token, such as `rockets:write`, which a client asks the token's issuer for. LaunchPad publishes the scopes a request needs.
_Avoid_: Permission, claim (that is what carries it), role (a role can stand for scopes, where an application says so); say service scope for the lifetime of services

**Policy**:
A named rule of ASP.NET Core's authorization, which the application writes and a request or an operation refers to by name.
_Avoid_: Access rule (that is what refers to it)

**Caller**:
Who sends a request: a signed-in user, a client application, a service identity, or nobody. A request sent by a handler has the caller of the service scope it is sent in.
_Avoid_: User (when it can be a service), principal, sender (that is the mediator's)

**Service identity**:
The name and scopes that code without a user gives itself for one service scope. LaunchPad never assumes one.
_Avoid_: System user, service account (that is the issuer's), background user

**Refusal**:
The answer to a caller who may not send a request: not signed in, or not allowed. A refused request never reaches its handler.
_Avoid_: Denial, rejection (a received event is rejected), authorization failure

**Domain primitive**:
A type that holds a value of a domain concept (an email address, an amount, an order's ID) and only accepts values its rules allow.
_Avoid_: Strong type (LaunchPad's earlier name for it; say domain primitive), wrapper, primitive on its own (that is a built-in type such as `int` or `string`, and Primitives is LaunchPad's package)

**Value object**:
A domain primitive that holds several values, validated together, such as an amount of money and its currency.
_Avoid_: Composite primitive, compound value, record (that is the C# declaration)

**Smart enum**:
A domain primitive whose values are a fixed set of named members, each with a value of its own and, optionally, data of its own (a label, a fee). Depending on how the smart enum is declared, a member can also behave differently from the other members.
_Avoid_: Enumeration class, enum (that is the C# `enum`), case (that is a union's)

**Strong ID**:
A domain primitive that identifies an entity, so the IDs of different entities can't be mixed up.
_Avoid_: Strongly typed ID, typed ID, entity key

**Primitive kind**:
A ready-made set of rules, such as email address, currency code or latitude, applied to a domain primitive the application declares.
_Avoid_: Shortcut (the name in the library Primitives was ported from; say primitive kind), ready-made type, preset

**Rules**:
The checks and normalizations that decide which values a domain primitive accepts, declared on it directly or brought by its primitive kind.
_Avoid_: Template (that is source written into a project), validator (that is one rule written as code), profile, constraints
