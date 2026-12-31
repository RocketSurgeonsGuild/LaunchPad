# A stream reports a failure by throwing

A stream has no response to answer with. Its handler returns the stream before it has run, and what a caller gets is items, so a stream request (`IStreamRequest<T>`) that fails outside its own items reports it by throwing when its first item is asked for. An operation that answers once still reports a failure with a case of its union response ([ADR-0006](0006-union-responses-over-every-transport.md)).

- **Validation.** The validation behaviors (`LaunchPadValidatorBehavior`, and `LaunchPadValidationBehavior` for ZeroAlloc.Validation) throw `ValidationFailedException` for a stream request that has errors, before its handler runs. A notification has no response either: `LaunchPadNotificationValidatorBehavior` throws the same exception for a publish, before any handler runs. Nor has a request with no response (an `IRequest`, which since Keryx 0.2 is no longer an `IRequest<Unit>`): the same behaviors throw for one that has errors. A request that answers once is answered with the `UnprocessableEntity` case of its response, and throws the same exception when its response has no case for the failures. LaunchPad reports such a request where it is compiled (LPAD1045), and it throws where that is turned off or where only the running application knows its validator.
- **Authorization.** [ADR-0022](0022-a-request-states-who-may-send-it.md)'s check will throw for the same requests, when its caller is refused: `NotAuthenticatedException` for one who isn't signed in and `NotAuthorizedException` for one who may not send the request. A handler can throw them too.
- **Other failures.** Foundation has `NotFoundException`, `NotAuthorizedException` and `RequestFailedException` again (and their base, `ProblemDetailsException`), which [#3216](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3216) removed. `NotAuthenticatedException` is new in 2.0 ([#3575](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3575)).
- **Transports.** Each answers these exceptions in its own error shape:

    | Exception                   | HTTP                                             | gRPC                                  | GraphQL code                                 |
    | --------------------------- | ------------------------------------------------ | ------------------------------------- | -------------------------------------------- |
    | `NotFoundException`         | 404                                              | `NotFound`                            | `NOTFOUND`                                   |
    | `NotAuthenticatedException` | 401                                              | `Unauthenticated`                     | `UNAUTHENTICATED`                            |
    | `NotAuthorizedException`    | 403                                              | `PermissionDenied`                    | `FORBIDDEN`                                  |
    | `RequestFailedException`    | 400                                              | `FailedPrecondition`                  | `FAILED`                                     |
    | `ValidationFailedException` | 422, with each failure (`Validation.AspNetCore`) | `InvalidArgument` (`Validation.Grpc`) | `BAD_USER_INPUT` (`Validation.HotChocolate`) |
    - **One kind of refusal has one answer.** `NotAuthenticatedException` and `NotAuthorizedException` have the status and code of the `Unauthorized` and `Forbidden` cases of a union response, and name that case as they do: `case` in the problem details, in the gRPC trailers and in the GraphQL extensions. The GraphQL code of `NotAuthorizedException` was `NOTAUTHORIZED` until [#3575](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3575). Over gRPC and GraphQL `ValidationFailedException` is answered as the `UnprocessableEntity` case too, `case` included; over HTTP it has the status and `errors` of that case and names none. The other exceptions keep their own codes and name no case.
    - **ASP.NET Core.** A stream throws while the result is written, where no MVC filter reaches, so the exception handler (`UseExceptionHandler()`) answers it: `ProblemDetailsJoint` gives it the status and writes the exception's message as the detail of the problem. `ValidationProblemDetailsJoint` registers its problem details writer ahead of ASP.NET Core's own, which otherwise answers first and leaves the failures out. The MVC filters (`Rocket.Surgery.LaunchPad.AspNetCore.Mvc`) answer an action that throws.
    - **gRPC.** `GrpcJoint` adds the interceptors, which now cover server streaming calls as well as unary ones, on the server only. What the exception says of itself is JSON in one binary trailer, `problem-details-bin`, since a text trailer can't hold every name and text ([#3664](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3664)).
    - **GraphQL.** `GraphqlErrorFilter` sets the message and the code, and leaves every other exception to HotChocolate, whose `IncludeExceptionDetails` decides what a client learns of it. GraphQL hosts have no streams (LPAD1015).

- **Streams of unions** are still carried by the generated servers, as ADR-0006 describes: value cases are streamed, and the first error case a handler yields ends the stream. Throwing is the other way for a stream to fail, and the only one open to the validation behaviors, which are generic over the item.

## Considered options

- **Validation answering an error item** (what the behaviors did for a stream of unions): it needed the item type to have an `UnprocessableEntity` case, and left a stream of plain values unvalidated or an error. Rejected.
- **Removing streams of unions**, so that throwing is a stream's only way to fail. Not done: the generated servers keep them, and what they become is a later decision.
- **One exception that carries any `Problem` case.** Smaller, and each case would keep its wire shape. Rejected in favour of the exceptions LaunchPad had before, which applications already know.

## Consequences

- A failure a stream throws, or a request whose response has no case for it, is not in the signature, so the generated OpenAPI document and `.proto` do not state it.
- Over HTTP the failure can only be answered before the first item is written. Once items are on the wire, an exception ends the response.
- An application must call `UseExceptionHandler()` for a stream's failure, or that of a request whose response has no case for it, to answer as problem details.
- The samples' `GetRocketLaunchRecords` streams `LaunchRecordModel` and throws `NotFoundException` for a missing rocket.
