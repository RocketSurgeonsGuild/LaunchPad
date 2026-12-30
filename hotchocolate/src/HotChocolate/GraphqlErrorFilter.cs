using HotChocolate;
using HotChocolate.Execution;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.HotChocolate;

/// <summary>
///     Gives the error of an exception that is meant for the client its message and its code: LaunchPad's own, and those of the application
///     that say what a client may know (<see cref="IProblemDetailsData" />). Any other error stays as HotChocolate makes it, whose
///     <c>IncludeExceptionDetails</c> decides whether an unexpected exception is described.
/// </summary>
internal class GraphqlErrorFilter : IErrorFilter
{
    public IError OnError(IError error)
    {
        // Rocket.Surgery.LaunchPad.Validation.HotChocolate adds the failures and the name of the case to this one.
        if (error.Exception is ValidationFailedException validation) return error.WithMessage(Message(validation.Message)).WithCode("BAD_USER_INPUT");
        if (error.Exception is not IProblemDetailsData data) return error;

        var builder = ErrorBuilder
                     .FromError(error)
                     .SetMessage(Message(error.Exception.Message, data.Title))
                     .SetCode(
                          error.Exception switch
                          {
                              NotFoundException => "NOTFOUND",
                              NotAuthenticatedException => "UNAUTHENTICATED",
                              NotAuthorizedException => "FORBIDDEN",
                              RequestFailedException => "FAILED",
                              _ => error.Code ?? "UNKNOWN",
                          }
                      );

        // A refusal has the code and the name of the case a union response has for it.
        if (error.Exception is NotAuthenticatedException) builder.SetExtension("case", nameof(Unauthorized));
        if (error.Exception is NotAuthorizedException) builder.SetExtension("case", nameof(Forbidden));
        return builder.WithProblemDetails(data).Build();

        // An error can't have an empty message, which an exception can.
        string Message(string message, string? title = null) =>
            !string.IsNullOrEmpty(message) ? message : !string.IsNullOrEmpty(title) ? title : error.Message;
    }
}
