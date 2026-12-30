using HotChocolate;
using HotChocolate.Execution;

using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.HotChocolate.Validation;

/// <summary>
///     Reports each failure of a request LaunchPad's validators rejected as a <c>VALIDATION</c> error, with the path of the member, the
///     rule's code, its severity and the values of the message's placeholders as extensions. The warnings and information that came with
///     the errors are reported the same way, with their own severity.
/// </summary>
[PublicAPI]
public sealed class ValidationErrorFilter : IErrorFilter
{
    /// <summary>The error code of a validation failure.</summary>
    public const string ValidationCode = "VALIDATION";

    /// <inheritdoc />
    public IError OnError(IError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (error.Exception is not ValidationFailedException exception) return error;
        var errors = exception.Result.Failures.Select(failure => ToError(error, failure)).ToArray();
        return errors switch
        {
            [] => error,
            [var single] => single,
            _ => new AggregateError(errors),
        };
    }

    private static IError ToError(IError error, ValidationFailure failure)
    {
        var arguments = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var argument in failure.Arguments)
        {
            arguments[argument.Key] = ValidationJson.Format(argument.Value);
        }

        return error
              .WithException(null)
              .RemoveExtension("message")
              .RemoveExtension("stackTrace")
              .WithMessage(failure.Message)
              .WithCode(ValidationCode)
              .SetExtension("propertyName", failure.Path)
              .SetExtension("errorCode", failure.Code)
              .SetExtension("severity", failure.Severity.ToString())
              .SetExtension("arguments", arguments);
    }
}
