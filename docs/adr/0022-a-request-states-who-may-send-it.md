# A request states who may send it, and the mediator refuses everyone else

A request carries its own **access rules**: `[RequireScope("rockets:write")]`, `[RequireAnyScope]`, `[RequirePolicy]` or `[RequireSignedIn]`. LaunchPad checks them in the mediator, so they hold however the request arrives: over HTTP, gRPC or GraphQL, from a Blazor Server page, a worker or another handler. The scopes are published in the OpenAPI, GraphQL and AsyncAPI documents. All of it is in the opt-in package `Rocket.Surgery.LaunchPad.Authorization`, and an application that doesn't use the package sees no change.

Until now only `Policy` and `Roles` on `[Operation<T>]` authorized anything. They guard one transport, nothing guards a request that is sent without one, and no document tells a client which scopes to ask for.

The user made these six decisions on 2026-12-28 ([#3324](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3324)):

1. **2.0 ships a small design on Microsoft's authorization types.** Policies, requirements and handlers are ASP.NET Core's, which applications already have and know. They work without ASP.NET Core, and under native AOT. Rules about the data itself ("only the owner"), list filters and rules exported to a browser come after 2.0, as a package of their own.
2. **A request with no access rule is a build error, and is refused at run time.** A forgotten rule is the mistake this design exists to prevent, and it can't be seen by using the application. `[AllowAnonymousRequest]` opens a request on purpose.
3. **Background work is refused unless its code names a service identity.** A missing user is more often a mistake than a decision, so it never turns into a service identity by itself.
4. **A role can stand for a scope**, through one list in the application. The list is empty by default and counts only for a caller without any scope claim. Some token issuers give services roles and no scopes; a user's token that has scopes must not get more from its roles.
5. **Scopes are strings.** They are names in somebody else's token, and a contract with the issuer.
6. **`Policy` and `Roles` stay on `[Operation<T>]`** for an application that wants only ASP.NET Core's authorization, and every transport enforces them or reports that it can't.

The rest follows from one principle: **it fails closed**. Whatever is missing (a rule, a policy, a handler, a caller, a way to answer), the request is refused and the log says why.

- **The check is compiled into the package**, not a template. A template is written only into a project that LaunchPad's build files reach, and one that isn't written leaves no trace. Keryx composes a compiled `[GlobalBehavior]` into every host that has the package's assembly, also through a library.
- **It runs before every other behavior**, at the very start of the pipeline, so a behavior of the application can't answer without it by accident.
- **A caller belongs to a service scope.** A scope has the user of its own HTTP request or Blazor session, or the service identity it was opened with, or nobody, and its caller ends with it. `HttpContext` is not trusted beyond its own scope, because work that one user's request sets off can run in another user's session.
- **The application tests itself when it starts.** The package sends itself requests that only the check answers correctly. An application whose pipelines don't have the check does not start.
- **The rules are read from the request's attributes at run time**, not from a registration that can be forgotten. The attributes are the same ones the documents are generated from.
- **The endpoint refuses first**, before the request is read, through ASP.NET Core's own authorization. That is for a better answer. The mediator is what guards the request.

[`docs/design/authorization.md`](../design/authorization.md) has the detail, and the trials behind these choices.

## Considered options

- **Finish [#3325](https://github.com/RocketSurgeonsGuild/LaunchPad/pull/3325)**, where a request names policy classes and each policy declares scopes. It was built on ZeroAlloc.Mediator and ZeroAlloc.Authorization, and LaunchPad uses neither any more. It made an application write a class for each scope, and a request without a policy passed. Its scope logic, OpenAPI output, challenge headers and test tokens are reused.
- **Ability rules in 2.0**, as in CASL: "can update a rocket that they own", evaluated on data, in queries and in the browser. An implementation was started and never finished. Rejected for 2.0: it is a language of its own, with a query translation and an export format to keep in step, and most of an API needs only scopes. The 2.0 attributes leave room for it.
- **Only ASP.NET Core's authorization, on the endpoints.** Rejected: it doesn't guard a request that a worker, a Blazor Server page or another handler sends, and a second transport for the same request has to repeat it.
- **Only the mediator.** Rejected: a caller who may not send a request would first learn what is wrong with its body.
- **Warn about a request with no rule, or let it run.** Rejected: a warning is overlooked among others, and the request is open meanwhile.
- **Find the caller through `HttpContext` wherever the code runs**, as most libraries do. Rejected: in a trial with two Blazor Server sessions it gave one user's session the rights of the other.
- **Give background work a service identity by default.** Rejected: a request that lost its user, through a new service scope or an expired connection, would gain rights by it.
- **Scopes as constants of a type, or an enum.** Rejected: the application can still declare constants, and a type of LaunchPad's would add a second name for each scope.
- **Ship the check as a template**, as LaunchPad does with validation and idempotency. Rejected, for the reasons above. A validation behavior that is missing is a bug; an authorization behavior that is missing is an open door.
- **Let an application state the rules of a library's request**, with an attribute on its assembly. Left out of 2.0: no library needs it so far, the application couldn't add the refusals to the library's response, and it needs a registration that can go missing. It can be added later.
- **Register the rules of each request from generated code.** Rejected: it adds a step that can be missing and gains nothing, since reading the attributes of a known type works under native AOT.

## Consequences

- Every request of an application that uses the package states a rule, those of its test projects included, and so do the requests of the libraries it references. An application can't state or change the rules of a library's request: one without a rule stays refused until the library states it.
- The response of a request that can be refused has the cases `Unauthorized` and `Forbidden`, or `Problem`. Streams and requests with no response throw instead ([ADR-0014](0014-a-stream-reports-a-failure-by-throwing.md)).
- Code that opens a service scope within a request says whose it is, or its requests are refused. Existing code that does this has to change.
- Keryx creates a handler's services before the check runs, so their constructors can't depend on there being a caller.
- An application's own behaviors, such as its audit log, don't see a refused request. LaunchPad logs and counts refusals itself.
- A handler that sends another guarded request needs a caller with the rights of both.
- A request a handler refuses with a rule of its own is not stored for an idempotency key any more, which changes [ADR-0016](0016-idempotency-is-a-mediator-behavior.md).
- The documents, which anyone can read ([ADR-0018](0018-an-operation-declares-its-audience.md)), now show the names of the scopes.
- LaunchPad guards requests and nothing else. Endpoints without a request, code that reads the database directly, and rules about the data stay with the application.
