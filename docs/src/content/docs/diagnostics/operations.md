---
title: Operations
description: What LPAD1001 to LPAD1065 mean, which are about operation hosts, requests, responses and the JSON they are read and written as.
---

The [API generators](../../guides/api-generators/) and their analyzers report these about operation hosts, the requests they list and what those answer. Turning an
error off doesn't repair what it is about: most of these operations are left out of the generated server, and stay out. Two operations with one
route (LPAD1008) are both generated, and clash when the application runs.

LPAD1011, LPAD1012, LPAD1013, LPAD1018 and LPAD1022 belonged to the generated clients, which were removed, and LPAD1016 to the support for
other mediators. Their IDs aren't used again.

## LPAD1001

**Error.** A type listed on a host is no Keryx request: it implements none of `IRequest<TResponse>`, `IRequest` and `IStreamRequest<TItem>`.

**To fix it:** implement the interface that fits what the operation answers. [The mediator](../../guides/api-generators/#the-mediator) has the three.

## LPAD1002

**Error.** The project of the host doesn't reference Keryx, which the generated server sends its requests through.

**To fix it:** add a `PackageReference` to `Keryx`.

## LPAD1003

**Error.** The route has a token, such as `{id}`, and the request has no member with that name to give the value to.

**To fix it:** rename the token or the member, or add the member.

## LPAD1004

**Error.** A member is marked `[ApiRoute]`, but the route of the operation has no token of its name.

**To fix it:** add the token to the route, or remove `[ApiRoute]`.

## LPAD1005

**Error.** A member that isn't a single value or an array of them would be bound from the route or the query string, such as an object or a `List<int>`. GET and DELETE take every member from there.

**To fix it:** use a verb with a body, use an array (`int[]`), mark the member `[ApiBody]`, or leave it out with `[ApiIgnore]`. See [binding](../../guides/api-generators/#binding-and-responses).

## LPAD1006

**Error.** The server can't build the request, because it can't set one of its members. A member that comes from the route or a header is set after the body was read, and one marked `[ApiIgnore]` or `[ApiService]` after the request was, on every transport. The message says what is in the way of a marked member: it has no public getter or setter, another member of the same name hides it, it is `[Obsolete]` as an error, or it only returns an object that a serializer can add to.

**To fix it:** give the member a public `set` accessor, or make the type a record and give it an `init` accessor. Where the request has no body, an `init` accessor or a constructor parameter is enough for a member that comes from the call. A collection that is computed, or returns a field (`=> _names`), can also be marked `[JsonIgnore]`, which keeps System.Text.Json from adding to it. An `[ApiIgnore]` member that nothing can set doesn't need the attribute where the request has a body, nor over gRPC and GraphQL.

## LPAD1007

**Error.** A member is bound from the route, the query string or a header, and its type can't be read from text.

**To fix it:** use a type that implements `IParsable<T>` or has a static `TryParse`, such as a [domain primitive](../../concepts/domain-primitives/), or send it in the body.

## LPAD1008

**Error.** Two operations have the same verb and route, so ASP.NET Core couldn't tell which one to call.

**To fix it:** give one of them another `Route`, `Verb` or `Group`. See [names, groups and routes](../../guides/api-generators/#names-groups-and-routes).

## LPAD1009

**Error.** Two GraphQL mutations have the same field name, on one host or on two.

**To fix it:** name one of them with `[ApiOperation(GraphQLName = "...")]`, or list the operation once.

## LPAD1010

**Error.** The generator writes members into an operation host, so the host has to be `partial`, and `static partial` for a Minimal API.

**To fix it:** add the modifiers, which the code fix does, and move a host that is inside another type to the top level.

## LPAD1014

**Warning.** A type is sent over code-first gRPC, and nothing says in which order its members are written.

**To fix it:** mark it `[DataContract]` and its members `[DataMember(Order = 1)]` and up, or use `[ProtoContract]`.

## LPAD1015

**Warning.** A GraphQL host lists an operation that answers a stream. A stream is no mutation, so it is skipped.

**To fix it:** list it on a host of another transport.

## LPAD1017

**Error.** Nothing says which transport the host is for, the project doesn't reference the library of that transport, or the class is a GraphQL **query** host, which isn't generated.

**To fix it:** derive the class from `ControllerBase`, mark it `[ExtendObjectType("Mutation")]`, or name it as [operation hosts](../../guides/api-generators/#operation-hosts) lists, and reference the library the message names. Write queries [by hand](../../guides/api-generators/#graphql-mutations).

## LPAD1019

**Error.** An operation that is a query is listed on a mutation host. An operation is a mutation unless its verb is GET.

**To fix it:** mark a mutation `[ApiOperation(GraphQLOperation = GraphQLOperation.Mutation)]`, or remove it from the host: queries are [written by hand](../../guides/api-generators/#graphql-mutations).

## LPAD1020

**Error.** The type an operation names as its `Input` can't be turned into the request.

**To fix it:** give it a public instance method `Create()` without parameters that returns the request.

## LPAD1021

**Warning.** A setting of `[OperationHost]` or `[Operation<T>]` does nothing on the transport of the host, which has no place for it. The message says why. These are the settings each transport leaves out:

| Host              | `[Operation<T>]`                                                                 | `[OperationHost]`                                         |
| ----------------- | -------------------------------------------------------------------------------- | --------------------------------------------------------- |
| Code-first gRPC   | `Name`, `Route`, `Verb`, `Version`, `Audience`, `Tags`, `Summary`, `Description` | `RoutePrefix`, `Version`, `VersionInQueryString`          |
| Proto-first gRPC  | `Route`, `Verb`, `Version`, `Audience`, `Tags`, `Summary`, `Description`         | `Group`, `RoutePrefix`, `Version`, `VersionInQueryString` |
| GraphQL mutations | `Route`, `Version`, `Audience`, `Tags`                                           | `Group`, `RoutePrefix`, `Version`, `VersionInQueryString` |

**To fix it:** remove the setting. To name a method of a code-first gRPC service, rename the request. LPAD1021 is never about the `[ApiOperation]` on a request, as hosts of several transports can serve the request and each takes what it has a place for.

A `Verb` counts on a GraphQL host too, where it says whether the operation is a query or a mutation, so it is not in the table.

## LPAD1023

**Warning.** A response marked `[Creates]` or `[Starts<T>]` is answered without a `Location`, as no operation the message names can be found for it, or one of its route values is missing.

**To fix it:** list the operation that reads the resource on a host of the same transport, and give the response the members its route needs.

## LPAD1024

**Warning.** A host takes its versions from the query string, and the project doesn't reference the package that maps them.

**To fix it:** reference `Asp.Versioning.Http` for a Minimal API, or `Asp.Versioning.Mvc` for controllers.

## LPAD1025

**Error.** A patch handler implements `GetRequest` and has nothing to send the patched request with.

**To fix it:** add a constructor parameter, field or property that is a Keryx `ISender`.

## LPAD1026

**Error.** `HandlePatch` is written into the handler, and a type that contains the handler isn't `partial`.

**To fix it:** add `partial` to the type the message names.

## LPAD1027

**Error.** `GetRequest` of a patch handler returns something else than the request it is about.

**To fix it:** return `Task<TRequest>` or `ValueTask<TRequest>`.

## LPAD1028

**Error.** A union response has a case besides its value case, and nothing says which status it is answered with.

**To fix it:** name it so that it starts or ends with a [status name](../../guides/api-generators/#union-responses), or mark it `[ApiError(statusCode)]`.

## LPAD1029

**Error.** A patch handler patches a type that isn't a Keryx request with a response, so there is nothing to send the patched request as.

**To fix it:** patch a request, or write the whole handler and apply the patch with `ApplyChanges`.

## LPAD1030

**Warning.** A Minimal API endpoint, generated or written by you, or an event host reads or writes a type as JSON, or an endpoint maps a form to it, and no `JsonSerializerContext` declares it. LaunchPad never uses reflection for JSON. The message says what fails: that endpoint, every endpoint of the application, or the OpenAPI document that describes it. It also reports a handler that returns a stream, which can't be written as JSON.

**To fix it:** add `[JsonSerializable(typeof(...))]` to a context and chain the context, which the code fix does as far as it can. Return
`TypedResults.Stream` for a stream. See [JSON and native AOT](../../guides/json-and-native-aot/).

## LPAD1040

**Error.** A proto-first host lists an operation, and the service in the `.proto` has no rpc of that name.

**To fix it:** rename the rpc, or name the operation after it with `[Operation<T>(Name = "...")]`.

## LPAD1041

**Error.** A proto-first host maps its messages with ZeroAlloc.Mapping, which the project doesn't reference.

**To fix it:** add a `PackageReference` to `ZeroAlloc.Mapping`.

## LPAD1042

**Error.** An operation doesn't fit its rpc.

**To fix it:** declare a unary rpc for an operation that answers once or not at all, and a server streaming rpc for a stream.

## LPAD1043

**Error.** An operation needs a mapping between a proto message and one of your types that isn't declared.

**To fix it:** declare the `[Map]` the message shows on a static partial class of the project.

## LPAD1044

**Error.** A mapping to a proto message only fills constructor parameters, and such a message has none, so it would stay empty.

**To fix it:** declare the form that fills an existing object, which the message shows.

## LPAD1045

**Error.** A request has validation rules, and its response has no case to answer the failures with. It doesn't matter where the rules are declared: in attributes (where the request says `[Validate]`), in a `Validate` function or validator class, or for a type the request derives from. For a request of another project it is reported at the function that adds the rules.

**To fix it:** make the response a union with an `UnprocessableEntity` case, or remove the rules. See [validation](../../guides/api-generators/#validation).

## LPAD1046

**Error.** A member marked `[ETag]` or `[IfMatch]` has a type that can't be an entity tag.

**To fix it:** use a `string`, a `byte[]`, or a type that implements both `ISpanParsable<T>` and `ISpanFormattable`. An `[IfMatch]` member may also be a list or an array of one of these, whose items aren't nullable.

## LPAD1047

**Error.** A response is marked both `[Starts<T>]` (202, work that finishes later) and `[Creates]` (201, a resource that exists now).

**To fix it:** keep the one that is true.

## LPAD1048

**Error.** A member marked `[RetryAfter]` is no number of seconds.

**To fix it:** make it an `int`, a `long` or a `TimeSpan`.

## LPAD1049

**Error.** A request implements `IIdempotent.IdempotencyKey` explicitly, or with a property that isn't public or can't be set. The servers fill the key from what the caller sends.

**To fix it:** declare `public IdempotencyKey? IdempotencyKey { get; init; }`, or make the request partial and declare no key, which LaunchPad then writes.

## LPAD1050

**Error.** A patch request has an `[IfMatch]` member, and the request it patches has none `HandlePatch` can give the entity tag to: none at all, one of another type, one that can't be set, or one that must have a value where the patch's may be null.

**To fix it:** give the full request an `[IfMatch]` member of the same type that can be set. See [entity tags on a patch](../../guides/api-generators/#entity-tags-on-a-patch).

## LPAD1051

**Error.** A request has an idempotency key, and its response can't say that a key was sent again with a different request, or while the first one still runs. It is reported at the response where the project declares it, and at the request for a response of another assembly.

**To fix it:** make the response a union with `UnprocessableEntity` and `Conflict` cases. See [idempotency](../../guides/api-generators/#idempotency).

## LPAD1052

**Error.** A request has `[Deprecated]`, which gives dates, and isn't `[Obsolete]`, which is what deprecates its operation.

**To fix it:** mark it `[Obsolete]` too.

## LPAD1053

**Error.** A date of `[Deprecated]` isn't a day, or the sunset comes before the deprecation.

**To fix it:** write each date as `yyyy-MM-dd`, the sunset last.

## LPAD1054

**Warning.** A host lists a request with `[Deprecated]`, and the server doesn't reference the package that sends the `Deprecation`, `Sunset` and `Link` headers.

**To fix it:** add a `PackageReference` to `Asp.Versioning.Http`.

## LPAD1055

**Warning.** The action of a controller you wrote reads or writes a type no `JsonSerializerContext` declares. The action works, and the OpenAPI document that lists it answers 500.

**To fix it:** add the type to a context, as for [LPAD1030](#lpad1030). The code fix does. See [controllers](../../guides/json-and-native-aot/#controllers).

## LPAD1056

**Error.** An operation on a GraphQL host sets `AuthenticationSchemes`. A GraphQL request is authenticated once, before any of its fields.

**To fix it:** put the schemes on the endpoint (`MapGraphQL().RequireAuthorization(...)`) and authorize the operation with `Policy` or `Roles`. See [authorization](../../guides/api-generators/#authorization).

## LPAD1057

**Error.** `AllowAnonymous` stands beside `Policy`, `Roles` or `AuthenticationSchemes`, on the operation or its host, and would turn them off.

**To fix it:** keep one of them.

## LPAD1058

**Error.** An attribute on the class of a host, on a class a controller or gRPC service derives from, or on a `Configure{Operation}` method, says who may call, from where or how often, and the transport never reads it. No operation of the host is generated.

**To fix it:** say it the way the message names, such as `RequireCors(...)` on what `Map{Host}()` returns. The table in [authorization](../../guides/api-generators/#authorization) has what each transport reads.

## LPAD1059

**Error.** A setting says who may call an operation, where it is served, which document describes it or what a header is called, and it is blank or can't be read. The generator can't see a constant that another source generator writes, nor what a route attribute of your own says. A role or scheme with a comma in it is reported too.

**To fix it:** write a literal or a constant declared in your own code, use ASP.NET Core's `[Route]`, and name each role or scheme on its own.

## LPAD1060

**Error.** An operation or its host lets anyone call, and the request has an access rule that would refuse them.

**To fix it:** remove `AllowAnonymous`, or replace the rules of the request with `[AllowAnonymousRequest]`. See [authorization](../../concepts/authorization/).

## LPAD1061

**Warning.** A library has a Minimal API or controller host and doesn't reference OpenAPI, so no document describes the operations of that host. LaunchPad writes the descriptions into the project of the host. A test project is not reported.

**To fix it:** reference `Rocket.Surgery.LaunchPad.OpenApi` in the library. If no document should have them, set `LaunchPadEnableOpenApi` to `false` there. See [OpenAPI documents](../../guides/api-generators/#openapi-documents).

## LPAD1062

**Error.** A member of a type inside the request is marked `[ApiIgnore]` or `[ApiService]`. The server fills the members of the request itself (and of its `Input`), and none further inside.

**To fix it:** move the member to the request, or use a type without it there. If the type is also a request of its own, declare another one for the members both have. See [members the server fills](../../guides/api-generators/#members-the-server-fills).

## LPAD1063

**Error.** A property marked `[ApiIgnore]` or `[ApiService]` isn't public, or has no public getter. A server is generated in another project as often as not, so it can only fill a member everybody can use.

**To fix it:** make the property public, with a public getter, or remove the attribute.

## LPAD1064

**Error.** The server can't tell what the default of a member marked `[ApiIgnore]` is. The message says why:

- The member is `required`, so whoever makes the request has to say what it is, whether it has an initializer or not.
- The request has derived types that a caller can send in its place (`[JsonDerivedType]`), each of which may give the member another default.
- The server can't make a request of its own to ask for the default: the type is abstract, or none of its public constructors has parameters that are all members with a public getter.

**To fix it:** take `required` away, or mark the constructor that sets the member `[SetsRequiredMembers]`. List an operation for each of the derived types, or give the type such a constructor. See [members the server fills](../../guides/api-generators/#members-the-server-fills).

## LPAD1065

**Error.** A serializer can set a member marked `[ApiIgnore]` or `[ApiService]`, or one of the request that has such a member inside, through something that isn't public:

- a `private set` or `internal init` beside a getter with code of its own,
- a constructor with a parameter of the member's name, which Hot Chocolate uses without being told to, for a member that is computed or returns a field,
- a property or field marked `[JsonInclude]`, `[DataMember]` or `[ProtoMember]`, or named by an attribute of protobuf-net on the type,
- any of these in a base class, whose type argument has the marked member.

Other projects don't see what isn't public, so a server that is generated in one can neither fill the member nor report it. This is reported in the project that declares the type, whatever transport serves the request.

**To fix it:** make the accessor, constructor or member public, or remove it. The server then fills the member, or reports what is in the way. A constructor that only your code uses can also give its parameter another name than the member's. For a base class of another project, take the marked member out of its type argument. See [members the server fills](../../guides/api-generators/#members-the-server-fills).
