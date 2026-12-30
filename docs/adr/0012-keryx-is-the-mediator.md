# Keryx is the mediator, and a validation failure is a union case

_Supersedes [ADR-0009](0009-drop-mediatr-support.md)'s five built-in mediator profiles and custom profiles, the statement in [ADR-0003](0003-explicit-operation-hosts.md) that operation hosts work with any mediator through a mediator profile, and the generated patch handler of [ADR-0004](0004-one-generator-assembly.md). The rest of those ADRs stands: MediatR is not supported, operations are reachable only through explicit operation hosts, and LaunchPad's generators are one analyzer assembly._

LaunchPad's API generators, packages and samples use one mediator, [Keryx](https://github.com/RocketSurgeonsGuild/Keryx) (package `Keryx`, namespace `Keryx`). The mediator profiles are removed: the five built-in ones (martinothamar/Mediator, ChannelMediator, Immediate.Handlers, Foundatio.Mediator and ZeroAlloc.Mediator), the custom profile declared with `[assembly: MediatorProfile]` and `[assembly: MediatorRequest]`, and `[ApiOperation(Response = ...)]` for requests without a marker interface. A request implements `Keryx.IRequest<TResponse>`, `Keryx.IRequest` or `Keryx.IStreamRequest<TItem>`, and a generated server injects `Keryx.ISender` and calls `Send` or `Stream`. LPAD1001 now means the type is not a Keryx request, and LPAD1002 that the project does not reference Keryx.

Five profiles meant five sets of rules for how a request names its response, how it is sent and where its handler is declared, each with its own source generator to stay compatible with, in every generator, sample and test. The differences leaked into the documentation (a matrix per feature) and into features that could only be built for some of them: patch handlers had no Foundatio form, and validation existed only for ZeroAlloc.Mediator. One mediator, maintained by the Rocket Surgeons Guild beside LaunchPad, removes the matrix.

## Hosts and registration

Keryx generates the mediator and its `AddKeryx()` registration only into a Keryx host: an executable or a test project, or a project that sets the `KeryxHost` MSBuild property. Foundation ships a template Joint, `LaunchPadKeryxJoint`, written into each Keryx host, which calls `AddKeryx()`, so an application registers nothing itself. The template is temporary: [Dovetail#520](https://github.com/RocketSurgeonsGuild/Dovetail/issues/520) asks Dovetail to ship that Joint.

A Keryx handler is a `private` method named `Handle` on a `partial` class, in the same assembly as its request, one handler per class. That holds for a received event too: the request is a type the receiving service derives from LaunchPad's `Received<TEvent>` ([ADR-0019](0019-events-are-declared-on-event-hosts.md)). There are no handler interfaces.

## Validation failures are a union case

ZeroAlloc.Validation is still the validator (`[Validate]` and its rule attributes on the request). ZeroAlloc.Mediator.Validation and its `ValidationFailedException` are gone, and with them the last exception LaunchPad's packages mapped to an error shape. A request that fails validation is answered with the `UnprocessableEntity` case of its union response and never reaches its handler, which completes [ADR-0006](0006-union-responses-over-every-transport.md): every error an operation answers is a case of its response, visible in its signature and its specs.

Foundation's `LaunchPadValidationBehavior` template is a global Keryx request and stream behavior, written into each Keryx host that references ZeroAlloc.Validation. In `Phase.Validation` it runs the request's `ValidatorFor<TRequest>` and, when validation fails, answers the case with the failures by the path of their member in `Errors`. A stream request has no response to answer with, so the behavior throws `ValidationFailedException` for it ([ADR-0014](0014-a-stream-reports-a-failure-by-throwing.md)).

The behavior is generic over the request and its response, so it cannot construct the response: a union has no common way to be built from one of its cases that a generic method can call. It resolves an `IUnprocessableEntityResult<TResult>` (new, in Foundation) from the services. LaunchPad's analyzer writes one for the response union of each request, in the project that declares the request, and registers them in `AddLaunchPadValidationResults()`, which the `LaunchPadValidationResultsJoint` template calls. A request with rules, wherever they are declared, whose response is not a union with an `UnprocessableEntity` (or `Problem`) case is an error, LPAD1045, and the behavior throws `ValidationFailedException` for one that has errors ([ADR-0014](0014-a-stream-reports-a-failure-by-throwing.md)).

Every transport then answers a validation failure the way it answers any `UnprocessableEntity` case: HTTP 422 problem details with `errors` (path to failures, each with its code and message, described in the OpenAPI document), gRPC `InvalidArgument`, and one GraphQL `BAD_USER_INPUT` error with `extensions.case` and `extensions.errors`.

## Packages

`Rocket.Surgery.LaunchPad.ZeroAlloc.Grpc` and `Rocket.Surgery.LaunchPad.ZeroAlloc.HotChocolate` are removed: they only mapped the exception. `Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore` keeps its OpenAPI schema transformer, which writes the validation rules into the schemas, and loses `ZeroAllocProblemDetailsJoint`, `ValidationFailureProblemDetails` and `ValidationFailureDetail`. `Rocket.Surgery.LaunchPad.ZeroAlloc.Blazor` is unchanged. The LaunchPad SDK no longer adds the two removed packages, and detects ZeroAlloc by a direct reference to `ZeroAlloc.Validation` only.

## Patch operations

The patch handler generator no longer writes `Handle`. Keryx's generator finds a handler by the `Handle` method in the application's source, and one generator cannot see another's output, so a generated `Handle` would be no handler to Keryx. The application writes `Handle` and calls a generated helper, `HandlePatch`, and implements the partial `GetRequest` the generator declares. `HandlePatch` applies the patch to the request `GetRequest` returns and sends it through the `ISender`, so the full request is validated like any other.

## Considered Options

- **Keep the mediator profiles and add Keryx as a sixth.** Rejected: it keeps the matrix, and validation as a union case and the patch helper would each need a form per mediator, or exist for one only.
- **Keep a custom profile as a way out.** Rejected: a profile describes how to send a request, but validation and patch handlers also depend on how the mediator finds handlers and composes behaviors, which a profile cannot describe.
- **Keep throwing `ValidationFailedException` and map it per transport.** Rejected: it is the exception mapping ADR-0006 removed for every other error, it needs a package per transport, and the failure is in no signature or spec.
- **Generate a validation behavior per request**, which knows the response union and needs no `IUnprocessableEntityResult<T>`. Rejected: one generator cannot see another's output. Keryx composes the pipelines from the behaviors in the source it is given, so a behavior LaunchPad's generator wrote would be invisible to Keryx in a host that declares its own requests. A template is written into the project before it compiles, so Keryx sees the one generic behavior, and the per-union part is a service it resolves.
- **Build the case in the behavior by reflection.** Rejected: LaunchPad doesn't find or build types by reflection, and it would not be native AOT safe.
- **Leave validation to each handler.** Rejected: every handler of a `[Validate]` request would repeat the same lines, and a handler that forgot them would run unvalidated.

## Consequences

- An application on another mediator library moves its requests and handlers to Keryx to use the API generators. There is no custom profile to describe another library.
- The response of every request with rules is a union with an `UnprocessableEntity` (or `Problem`) case, or the project doesn't compile (LPAD1045).
- The wire shapes of a validation failure changed. HTTP `errors` is an object of the member's path to objects with `code`, `message` and `arguments`, no longer a list of objects with `propertyName`, `errorMessage` and `errorCode`. The same form answers a stream and a request without a response, and the 400 of an `Invalid` case, so a client has one parser and doesn't lose the code. GraphQL answers one `BAD_USER_INPUT` error, no longer one `VALIDATION` error per failure. gRPC answers `InvalidArgument` with the `case` trailer and every failure in the `validation-failures-bin` trailer, without a trailer per property. Both answer a failure that is thrown in the same form.
- Foundation's JSON context declares `Dictionary<string, ValidationError[]>` and `IReadOnlyDictionary<string, ValidationError[]>`, the `Errors` of `Invalid` and `UnprocessableEntity`.
- A patch handler written for the generated `Handle` adds a `Handle` method that calls `HandlePatch`. LPAD1025, LPAD1026, LPAD1027 and LPAD1029 report a handler the helper can't be written for.
- LaunchPad's `GLOSSARY.md` entries for mediator and mediator profile change with this decision.

## Amended

Amended 2026-12-04: ZeroAlloc.Validation is removed ([ADR-0013](0013-launchpad-owns-validation.md)). The validator is LaunchPad's own: Foundation's `LaunchPadValidatorBehavior` template runs the request's `IValidator<TRequest>` in `Phase.Validation`, in every Keryx host, and the analyzer writes the `IUnprocessableEntityResult<TResult>` of the response union of every request, since any request may have a validator. `Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore` and `Rocket.Surgery.LaunchPad.ZeroAlloc.Blazor` are gone; `Rocket.Surgery.LaunchPad.Validation.AspNetCore` and `Rocket.Surgery.LaunchPad.Validation.Blazor` do what they did. The rest of this decision stands.
