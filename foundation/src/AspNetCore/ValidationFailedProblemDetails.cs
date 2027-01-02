using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.AspNetCore;

/// <summary>
///     The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about.
///     The warnings and information that came with them are <see cref="ValidationNotices" />, which travel in a header of the response.
/// </summary>
[PublicAPI]
public sealed class ValidationFailedProblemDetails : ProblemDetails
{
    /// <summary>
    ///     Creates the problem details for the result of a <see cref="ValidationFailedException" />.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The problem details.</returns>
    public static ValidationFailedProblemDetails From(ValidationFailedException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return From(exception.Result);
    }

    /// <summary>
    ///     Creates the problem details for a result.
    /// </summary>
    /// <param name="result">The result of a validation.</param>
    /// <returns>The problem details.</returns>
    public static ValidationFailedProblemDetails From(ValidationResult result) => new()
    {
        Status = StatusCodes.Status422UnprocessableEntity,
        Title = "One or more validation errors occurred.",
        Errors = result.ToUnprocessableEntity().Errors,
    };

    /// <summary>
    ///     The errors, by the path of the member each is about (empty for the request as a whole): the same as in the
    ///     <see cref="UnprocessableEntity" /> case of a response.
    /// </summary>
    public IReadOnlyDictionary<string, ValidationError[]> Errors { get; init; } = new Dictionary<string, ValidationError[]>(StringComparer.Ordinal);
}
