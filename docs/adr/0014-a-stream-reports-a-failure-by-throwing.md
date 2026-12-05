# A stream reports a failure by throwing

A stream has no response to answer with. Its handler returns the stream before it has run, and what a caller gets is items, so a stream request (`IStreamRequest<T>`) reports a failure by throwing when its first item is asked for, and its items are plain values. An operation that answers once still reports a failure with a case of its union response ([ADR-0006](0006-union-responses-over-every-transport.md)).

- **Validation.** The validation behaviors (`LaunchPadValidatorBehavior`, and `LaunchPadValidationBehavior` for ZeroAlloc.Validation) throw `ValidationFailedException` for a stream request that has errors, before its handler runs. A notification has no response either: `LaunchPadNotificationValidatorBehavior` throws the same exception for a publish, before any handler runs. A request that answers once is still answered with the `UnprocessableEntity` case of its response.
- **Other failures.** Foundation has `NotFoundException`, `NotAuthorizedException` and `RequestFailedException` again (and their base, `ProblemDetailsException`), which [#3216](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3216) removed.
- **Transports.** Each answers these exceptions in its own error shape:

    | Exception                   | HTTP                                             | gRPC                                  | GraphQL code                             |
    | --------------------------- | ------------------------------------------------ | ------------------------------------- | ---------------------------------------- |
    | `NotFoundException`         | 404                                              | `NotFound`                            | `NOTFOUND`                               |
    | `NotAuthorizedException`    | 403                                              | `PermissionDenied`                    | `NOTAUTHORIZED`                          |
    | `RequestFailedException`    | 400                                              | `FailedPrecondition`                  | `FAILED`                                 |
    | `ValidationFailedException` | 422, with each failure (`Validation.AspNetCore`) | `InvalidArgument` (`Validation.Grpc`) | `VALIDATION` (`Validation.HotChocolate`) |
    - **ASP.NET Core.** A stream throws while the result is written, where no MVC filter reaches, so the exception handler (`UseExceptionHandler()`) answers it: `ProblemDetailsJoint` gives it the status and writes the exception's message as the detail of the problem. `ValidationProblemDetailsJoint` registers its problem details writer ahead of ASP.NET Core's own, which otherwise answers first and leaves the failures out. The MVC filters (`Rocket.Surgery.LaunchPad.AspNetCore.Mvc`) answer an action that throws.
    - **gRPC.** `GrpcJoint` adds the interceptors, which now cover server streaming calls as well as unary ones.
    - **GraphQL.** `GraphqlErrorFilter` sets the code. GraphQL hosts have no streams (LPAD1015).

- **Generated servers** no longer carry a stream of unions. A stream operation whose items are a union is LPAD1046, an error, and is left out.

## Considered options

- **A stream of unions** (what LaunchPad had): each item was a union, and the first error case ended the stream, as the response's problem when nothing was written yet and otherwise as a last item. Every item paid for the union, a client had to tell a last error item from a value, and a validation failure needed the item type to have an `UnprocessableEntity` case. Rejected.
- **One exception that carries any `Problem` case.** Smaller, and each case would keep its wire shape. Rejected in favour of the exceptions LaunchPad had before, which applications already know.

## Consequences

- A stream's failures are not in its signature, so the generated OpenAPI document and `.proto` do not state them: a stream endpoint documents its 200 only.
- Over HTTP the failure can only be answered before the first item is written. Once items are on the wire, an exception ends the response.
- An application must call `UseExceptionHandler()` for a stream's failure to answer as problem details.
- The samples' `GetRocketLaunchRecords` streams `LaunchRecordModel` and throws `NotFoundException` for a missing rocket.
