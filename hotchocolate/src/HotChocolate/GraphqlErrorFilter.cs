using HotChocolate;
using HotChocolate.Execution;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.HotChocolate;

internal class GraphqlErrorFilter : IErrorFilter
{
    /*
     protected virtual IErrorBuilder FormatFailure(ValidationFailure failure)

    {
        var builder = ErrorBuilder
                     .New()
                     .SetMessage(failure.ErrorMessage)
                     .SetCode(failure.ErrorCode)
                     .SetExtension("errorCode", failure.ErrorCode)
                     .SetExtension("errorMessage", failure.ErrorMessage)
                     .SetExtension("attemptedValue", failure.AttemptedValue)
                     .SetExtension("severity", failure.Severity);

        if (!string.IsNullOrWhiteSpace(failure.PropertyName))
        {
            builder = builder
                     .SetExtension("field", failure.PropertyName)
                     .SetExtension("propertyName", failure.PropertyName);
        }

        return builder;
    }
    */

    public IError OnError(IError error)
    {
        /*
        if (error.Exception is ValidationException vx)
        {
            var childErrors =
                vx
                   .Errors
                   .Select(failure => FormatFailure(failure).Build());
            error = new AggregateError(childErrors);
            error.WithCode("VALIDATION");
        }
        */

        var builder = ErrorBuilder.FromError(error);

        if (error.Exception is { })
        {
            builder
               .SetException(error.Exception)
               .SetMessage(error.Exception?.Message ?? error.Message)
               .SetCode(error.Code ?? "UNKNOWN");
        }

        // A refusal has the code and the name of the case a union response has for it.
        if (error.Exception is NotAuthenticatedException) builder.SetExtension("case", nameof(Unauthorized));
        if (error.Exception is NotAuthorizedException) builder.SetExtension("case", nameof(Forbidden));
        if (error.Exception is IProblemDetailsData ex) builder.WithProblemDetails(ex);

        switch (error.Exception)
        {
            case NotFoundException:
                {
                    builder.SetCode("NOTFOUND");
                    break;
                }

            case NotAuthenticatedException:
                {
                    builder.SetCode("UNAUTHENTICATED");
                    break;
                }

            case NotAuthorizedException:
                {
                    builder.SetCode("FORBIDDEN");
                    break;
                }

            case RequestFailedException:
                {
                    builder.SetCode("FAILED");
                    break;
                }

            default:
                break;
        }

        return builder.Build();
    }
}
