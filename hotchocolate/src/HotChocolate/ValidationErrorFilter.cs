using HotChocolate;
using HotChocolate.Execution;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.HotChocolate;

/// <summary>
///     Reports a request LaunchPad's validators rejected as the generated fields report the <see cref="UnprocessableEntity" /> case of a union:
///     one <c>BAD_USER_INPUT</c> error with the name of the case in <c>extensions.case</c> and every failure in <c>extensions.errors</c>, by the
///     path of its member. The warnings and information that came with the errors go to the <see cref="ValidationNotices" />.
/// </summary>
[PublicAPI]
public sealed class ValidationErrorFilter : IErrorFilter
{
    /// <summary>The error code of a rejected request.</summary>
    public const string ErrorCode = "BAD_USER_INPUT";

    /// <inheritdoc />
    public IError OnError(IError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (error.Exception is not ValidationFailedException exception) return error;
        ValidationNotices.Current?.Add(exception.Result);
        var rejected = exception.Result.ToUnprocessableEntity();
        return error
              .WithException(null)
              .RemoveExtension("message")
              .RemoveExtension("stackTrace")
              .WithMessage(rejected.Detail!)
              .WithCode(ErrorCode)
              .SetExtension("case", nameof(UnprocessableEntity))
              .SetExtension("errors", ValidationErrors.ToExtension(rejected.Errors));
    }
}
